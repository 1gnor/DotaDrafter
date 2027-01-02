package main

import (
	"bufio"
	"compress/bzip2"
	"compress/gzip"
	"encoding/json"
	"flag"
	"fmt"
	"io"
	"math"
	"os"
	"sort"
	"strings"

	"github.com/dotabuff/manta"
	"github.com/dotabuff/manta/dota"
	"github.com/klauspost/compress/zstd"
)

type DamageItem struct {
	Inflictor string `json:"inflictor"`
	Type      string `json:"type"` // Physical | Magical | Pure | Other
	Amount    int    `json:"amount"`
	Hits      int    `json:"hits"`
	Attacker  string `json:"attacker,omitempty"`
}

type CastItem struct {
	Key   string `json:"key"`
	Count int    `json:"count"`
}

type KillRecord struct {
	Time         int          `json:"t"`
	Killer       string       `json:"killer"`
	KillerTeam   int          `json:"killer_team"`
	Victim       string       `json:"victim"`
	VictimTeam   int          `json:"victim_team"`
	U            float64      `json:"u,omitempty"`
	V            float64      `json:"v,omitempty"`
	HasPos       bool         `json:"has_pos,omitempty"`
	Damage       []DamageItem `json:"damage,omitempty"`
	AssistDamage []DamageItem `json:"assist_damage,omitempty"`
	Targeted     []CastItem   `json:"targeted,omitempty"`
	Items        []CastItem   `json:"items,omitempty"`
}

type PointEvent struct {
	Time   int     `json:"t"`
	Team   int     `json:"team"`
	Label  string  `json:"label,omitempty"`
	U      float64 `json:"u"`
	V      float64 `json:"v"`
	HasPos bool    `json:"has_pos"`
}

type HeroTrack struct {
	Npc  string  `json:"npc"`
	Team int     `json:"team"`
	Pts  [][]int `json:"pts"` // [timeSec, u*1000, v*1000, alive(1/0)]
}

type TeleportEvent struct {
	Time  int     `json:"t"`
	Hero  string  `json:"hero"`
	Team  int     `json:"team"`
	Key   string  `json:"key"`
	FromU float64 `json:"from_u"`
	FromV float64 `json:"from_v"`
	ToU   float64 `json:"to_u"`
	ToV   float64 `json:"to_v"`
}

type Output struct {
	OK        bool            `json:"ok"`
	V         int             `json:"v,omitempty"`
	Error     string          `json:"error,omitempty"`
	Duration  int             `json:"duration"`
	Kills     []KillRecord    `json:"kills"`
	Roshan    []PointEvent    `json:"roshan"`
	Couriers  []PointEvent    `json:"couriers"`
	Buybacks  []PointEvent    `json:"buybacks"`
	Teleports []TeleportEvent `json:"teleports"`
	Tracks    []HeroTrack     `json:"tracks"`
}

type dmgEvent struct {
	t         float64
	attacker  string
	attTeam   int
	target    string
	inflictor string
	dmgType   string
	amount    int
}

type castEvent struct {
	t         float64
	attacker  string
	target    string
	key       string
	isItem    bool
	isTargetH bool
}

type heroPos struct {
	npc   string
	team  int
	u     float64
	v     float64
	alive bool
	t     float64
}

func worldToUV(cellX, cellY int, vecX, vecY float64) (float64, float64) {
	gx := (float64(cellX)*128.0 + vecX) / 128.0
	gy := (float64(cellY)*128.0 + vecY) / 128.0
	u := (gx - 64.0) / 127.0
	v := (127.0 - (gy - 64.0)) / 127.0
	if u < 0.02 {
		u = 0.02
	} else if u > 0.98 {
		u = 0.98
	}
	if v < 0.02 {
		v = 0.02
	} else if v > 0.98 {
		v = 0.98
	}
	return u, v
}

func rawLocToUV(x, y float64) (float64, float64, bool) {
	if math.IsNaN(x) || math.IsNaN(y) || (x == 0 && y == 0) {
		return 0, 0, false
	}
	// Dota 2 combatlog LocationX/Y can be world units (-8500..8500) or grid units
	if math.Abs(x) > 300 || math.Abs(y) > 300 {
		gx := x/128.0 + 128.0
		gy := y/128.0 + 128.0
		u := (gx - 64.0) / 127.0
		v := (127.0 - (gy - 64.0)) / 127.0
		if u >= 0 && u <= 1 && v >= 0 && v <= 1 {
			return clamp01(u), clamp01(v), true
		}
		return 0, 0, false
	}
	u := (x - 64.0) / 127.0
	v := (127.0 - (y - 64.0)) / 127.0
	return clamp01(u), clamp01(v), true
}

func clamp01(v float64) float64 {
	if v < 0.02 {
		return 0.02
	}
	if v > 0.98 {
		return 0.98
	}
	return v
}

func dmgTypeStr(dt uint32) string {
	switch dt {
	case 1:
		return "Physical"
	case 2:
		return "Magical"
	case 4:
		return "Pure"
	default:
		return "Other"
	}
}

func classToNpcHero(className string) string {
	// CDOTA_Unit_Hero_PrimalBeast -> cannot cleanly reconstruct snake_case for all heroes,
	// so prefer m_iUnitName or CombatLogNames; fallback strips prefix.
	s := strings.TrimPrefix(className, "CDOTA_Unit_Hero_")
	var b strings.Builder
	b.WriteString("npc_dota_hero_")
	for i, r := range s {
		if i > 0 && r >= 'A' && r <= 'Z' {
			prev := rune(s[i-1])
			if prev >= 'a' && prev <= 'z' {
				b.WriteByte('_')
			}
		}
		b.WriteRune(r)
	}
	return strings.ToLower(b.String())
}

func readFloat32(e *manta.Entity, key string) (float64, bool) {
	v, ok := e.GetFloat32(key)
	if !ok || math.IsNaN(float64(v)) || math.IsInf(float64(v), 0) {
		return 0, false
	}
	return float64(v), true
}

func readInt(e *manta.Entity, key string) (int, bool) {
	if v, ok := e.GetUint64(key); ok {
		return int(v), true
	}
	if v, ok := e.GetInt32(key); ok {
		return int(v), true
	}
	if v, ok := e.GetUint32(key); ok {
		return int(v), true
	}
	return 0, false
}

func isRealHeroEntity(e *manta.Entity) bool {
	if !strings.HasPrefix(e.GetClassName(), "CDOTA_Unit_Hero_") {
		return false
	}
	if h, ok := e.GetUint32("m_hReplicatingOtherHeroModel"); ok && h != 0 && h != 16777215 && h != 0xFFFFFFFF {
		return false
	}
	if h64, ok := e.GetUint64("m_hReplicatingOtherHeroModel"); ok && h64 != 0 && h64 != 16777215 && h64 != 0xFFFFFFFF {
		return false
	}
	return true
}

var summonPrefixOwners = []struct {
	prefix string
	owner  string
}{
	{"npc_dota_brewmaster_", "npc_dota_hero_brewmaster"},
	{"npc_dota_lone_druid_bear", "npc_dota_hero_lone_druid"},
	{"npc_dota_visage_familiar", "npc_dota_hero_visage"},
	{"npc_dota_warlock_golem", "npc_dota_hero_warlock"},
	{"npc_dota_warlock_minor_imp", "npc_dota_hero_warlock"},
	{"npc_dota_shadow_shaman_ward", "npc_dota_hero_shadow_shaman"},
	{"npc_dota_shadow_shaman_mass_serpent_ward", "npc_dota_hero_shadow_shaman"},
	{"npc_dota_witch_doctor_death_ward", "npc_dota_hero_witch_doctor"},
	{"npc_dota_venomancer_plague_ward", "npc_dota_hero_venomancer"},
	{"npc_dota_lycan_wolf", "npc_dota_hero_lycan"},
	{"npc_dota_beastmaster_boar", "npc_dota_hero_beastmaster"},
	{"npc_dota_beastmaster_hawk", "npc_dota_hero_beastmaster"},
	{"npc_dota_beastmaster_raptor", "npc_dota_hero_beastmaster"},
	{"npc_dota_broodmother_spider", "npc_dota_hero_broodmother"},
	{"npc_dota_invoker_forged_spirit", "npc_dota_hero_invoker"},
	{"npc_dota_eidolon", "npc_dota_hero_enigma"},
	{"npc_dota_lesser_eidolon", "npc_dota_hero_enigma"},
	{"npc_dota_greater_eidolon", "npc_dota_hero_enigma"},
	{"npc_dota_dire_eidolon", "npc_dota_hero_enigma"},
	{"npc_dota_enigma_eidolon", "npc_dota_hero_enigma"},
	{"npc_dota_furion_treant", "npc_dota_hero_furion"},
	{"npc_dota_unit_undying_zombie", "npc_dota_hero_undying"},
	{"npc_dota_clinkz_skeleton", "npc_dota_hero_clinkz"},
	{"npc_dota_wraith_king_skeleton", "npc_dota_hero_skeleton_king"},
	{"npc_dota_pugna_nether_ward", "npc_dota_hero_pugna"},
	{"npc_dota_weaver_swarm", "npc_dota_hero_weaver"},
	{"npc_dota_techies_", "npc_dota_hero_techies"},
	{"npc_dota_gyrocopter_homing_missile", "npc_dota_hero_gyrocopter"},
	{"npc_dota_grimstroke_ink_creature", "npc_dota_hero_grimstroke"},
	{"npc_dota_rattletrap_cog", "npc_dota_hero_rattletrap"},
	{"npc_dota_elder_titan_ancestral_spirit", "npc_dota_hero_elder_titan"},
	{"npc_dota_phoenix_sun", "npc_dota_hero_phoenix"},
	{"npc_dota_lich_ice_spire", "npc_dota_hero_lich"},
	{"npc_dota_zeus_cloud", "npc_dota_hero_zuus"},
	{"npc_dota_tusk_frozen_sigil", "npc_dota_hero_tusk"},
	{"npc_dota_templar_assassin_psionic_trap", "npc_dota_hero_templar_assassin"},
	{"npc_dota_juggernaut_healing_ward", "npc_dota_hero_juggernaut"},
	{"npc_dota_arc_warden_tempest", "npc_dota_hero_arc_warden"},
	{"npc_dota_shadow_demon_demonic", "npc_dota_hero_shadow_demon"},
	{"npc_dota_mars_arena_soldier", "npc_dota_hero_mars"},
	{"npc_dota_muerta_revenant", "npc_dota_hero_muerta"},
	{"npc_dota_ringmaster_", "npc_dota_hero_ringmaster"},
	{"npc_dota_kez_", "npc_dota_hero_kez"},
	{"npc_dota_earth_spirit_stone", "npc_dota_hero_earth_spirit"},
	{"npc_dota_razor_plasma", "npc_dota_hero_razor"},
	{"npc_dota_treant_eyes", "npc_dota_hero_treant"},
	{"npc_dota_dark_seer_wall", "npc_dota_hero_dark_seer"},
	{"npc_dota_bex_", "npc_dota_hero_bex"},
}

func resolveSummonOwner(attacker, damageSource string) string {
	// Source 2 sets damage_source_name to the owning hero even for Chen-dominated enemy summons & neutral creeps!
	if strings.HasPrefix(damageSource, "npc_dota_hero_") {
		return damageSource
	}
	if attacker == "" || strings.HasPrefix(attacker, "npc_dota_hero_") {
		return attacker
	}
	low := strings.ToLower(attacker)
	for _, entry := range summonPrefixOwners {
		if strings.HasPrefix(low, entry.prefix) {
			return entry.owner
		}
	}
	return attacker
}

func main() {
	inPath := flag.String("in", "", "path to .dem or .dem.bz2 replay")
	outPath := flag.String("out", "", "path to output .json")
	flag.Parse()

	if *inPath == "" || *outPath == "" {
		writeErr(*outPath, "usage: demparser -in <replay.dem[.bz2]> -out <out.json>")
		os.Exit(1)
	}

	f, err := os.Open(*inPath)
	if err != nil {
		writeErr(*outPath, "open replay: "+err.Error())
		os.Exit(1)
	}
	defer f.Close()

	br := bufio.NewReaderSize(f, 64*1024)
	magic, _ := br.Peek(4)
	var r io.Reader = br
	if len(magic) >= 4 && magic[0] == 0x28 && magic[1] == 0xB5 && magic[2] == 0x2F && magic[3] == 0xFD {
		zr, zerr := zstd.NewReader(br)
		if zerr != nil {
			writeErr(*outPath, "init zstd: "+zerr.Error())
			os.Exit(1)
		}
		defer zr.Close()
		r = zr
	} else if len(magic) >= 3 && magic[0] == 'B' && magic[1] == 'Z' && magic[2] == 'h' {
		r = bzip2.NewReader(br)
	} else if len(magic) >= 2 && magic[0] == 0x1F && magic[1] == 0x8B {
		gr, gerr := gzip.NewReader(br)
		if gerr != nil {
			writeErr(*outPath, "init gzip: "+gerr.Error())
			os.Exit(1)
		}
		defer gr.Close()
		r = gr
	}

	p, err := manta.NewStreamParser(r)
	if err != nil {
		writeErr(*outPath, "init parser: "+err.Error())
		os.Exit(1)
	}

	var gameStartTime float64
	var curRawTime float64
	var maxGameTime float64
	lastSampleSec := -1

	// Track raw timestamps in seconds so we can normalize by gameStartTime AFTER parsing completes
	type rawTrackPt struct {
		rawSec int
		u1000  int
		v1000  int
		alive  int
	}
	rawTrackMap := make(map[string][]rawTrackPt)
	type rawKillEntry struct {
		rawT float64
		rec  KillRecord
	}
	var rawKills []rawKillEntry
	type rawPtEntry struct {
		rawT float64
		pe   PointEvent
	}
	var rawRoshan []rawPtEntry
	var rawCouriers []rawPtEntry
	var rawBuybacks []rawPtEntry
	type rawTpEntry struct {
		rawT float64
		ev   TeleportEvent
	}
	var rawTeleports []rawTpEntry
	type pendingTp struct {
		rawT float64
		key  string
	}
	pendingTps := make(map[string]pendingTp)
	lastTpRawT := make(map[string]float64)

	// Active positions by hero entity index & by npc name
	latestHeroPos := make(map[string]heroPos)
	heroTeamMap := make(map[string]int)
	roshanU, roshanV := 0.0, 0.0
	roshanHasPos := false

	// Rolling buffers
	var dmgBuf []dmgEvent
	var castBuf []castEvent

	out := Output{
		OK:        true,
		V:         2,
		Kills:     []KillRecord{},
		Roshan:    []PointEvent{},
		Couriers:  []PointEvent{},
		Buybacks:  []PointEvent{},
		Teleports: []TeleportEvent{},
		Tracks:    []HeroTrack{},
	}

	lookupCL := func(idx uint32) string {
		s, ok := p.LookupStringByIndex("CombatLogNames", int32(idx))
		if !ok {
			return ""
		}
		return s
	}

	// Track hero entities & game clock
	heroEntToNpc := make(map[int32]string)
	p.OnEntity(func(e *manta.Entity, op manta.EntityOp) error {
		cn := e.GetClassName()
		if cn == "CDOTAGamerulesProxy" {
			if gst, ok := readFloat32(e, "m_pGameRules.m_flGameStartTime"); ok && gst > 0 {
				gameStartTime = gst
			}
			return nil
		}

		if cn == "CDOTA_Unit_Roshan" {
			cx, okX := readInt(e, "CBodyComponent.m_cellX")
			cy, okY := readInt(e, "CBodyComponent.m_cellY")
			vx, okVX := readFloat32(e, "CBodyComponent.m_vecX")
			vy, okVY := readFloat32(e, "CBodyComponent.m_vecY")
			if okX && okY && okVX && okVY {
				roshanU, roshanV = worldToUV(cx, cy, vx, vy)
				roshanHasPos = true
			}
			return nil
		}

		if !strings.HasPrefix(cn, "CDOTA_Unit_Hero_") {
			return nil
		}
		idx := e.GetIndex()
		if op.Flag(manta.EntityOpDeleted) {
			delete(heroEntToNpc, idx)
			return nil
		}
		if !isRealHeroEntity(e) {
			return nil
		}
		if team, okT := readInt(e, "m_iTeamNum"); okT && (team == 2 || team == 3) {
			npc := heroEntToNpc[idx]
			if npc == "" {
				npc = classToNpcHero(cn)
				heroEntToNpc[idx] = npc
			}
			cx, okX := readInt(e, "CBodyComponent.m_cellX")
			cy, okY := readInt(e, "CBodyComponent.m_cellY")
			vx, okVX := readFloat32(e, "CBodyComponent.m_vecX")
			vy, okVY := readFloat32(e, "CBodyComponent.m_vecY")
			if okX && okY && okVX && okVY {
				u, v := worldToUV(cx, cy, vx, vy)
				life, okL := readInt(e, "m_lifeState")
				alive := !okL || life == 0
				prev, exists := latestHeroPos[npc]
				if exists && curRawTime > 0 && prev.alive && alive {
					dt := curRawTime - prev.t
					dist := math.Hypot(u-prev.u, v-prev.v)
					if dt >= 0 && dt <= 2.2 && dist >= 0.14 && curRawTime-lastTpRawT[npc] > 1.5 {
						tpKey := "tp"
						if pt, ok := pendingTps[npc]; ok && curRawTime-pt.rawT <= 8.5 {
							tpKey = pt.key
							delete(pendingTps, npc)
						} else if dist >= 0.65 && ((prev.u < 0.25 && prev.v < 0.25 && u > 0.75 && v > 0.75) || (prev.u > 0.75 && prev.v > 0.75 && u < 0.25 && v < 0.25)) {
							tpKey = "twin_gate"
						}
						lastTpRawT[npc] = curRawTime
						rawTeleports = append(rawTeleports, rawTpEntry{
							rawT: curRawTime,
							ev: TeleportEvent{
								Hero:  npc,
								Team:  team,
								Key:   tpKey,
								FromU: prev.u,
								FromV: prev.v,
								ToU:   u,
								ToV:   v,
							},
						})
					}
				}
				if !exists || math.Abs(prev.t-curRawTime) > 0.2 || alive {
					latestHeroPos[npc] = heroPos{npc: npc, team: team, u: u, v: v, alive: alive, t: curRawTime}
				}
				heroTeamMap[npc] = team
			}
		}

		// Sample all hero positions once per combatlog second
		if curRawTime > 0 {
			sec := int(math.Floor(curRawTime))
			if sec > lastSampleSec && sec <= 12000 {
				lastSampleSec = sec
				for npc, hp := range latestHeroPos {
					al := 0
					if hp.alive {
						al = 1
					}
					rawTrackMap[npc] = append(rawTrackMap[npc], rawTrackPt{
						rawSec: sec,
						u1000:  int(math.Round(hp.u * 1000)),
						v1000:  int(math.Round(hp.v * 1000)),
						alive:  al,
					})
				}
			}
		}
		return nil
	})

	// Combat log: exact per-kill damage, damage type, targeted spells/items, Roshan, courier, buybacks
	p.Callbacks.OnCMsgDOTACombatLogEntry(func(m *dota.CMsgDOTACombatLogEntry) error {
		t := float64(m.GetTimestamp())
		if t > curRawTime {
			curRawTime = t
		}
		if t > maxGameTime {
			maxGameTime = t
		}

		clType := m.GetType()
		attacker := lookupCL(m.GetAttackerName())
		damageSource := lookupCL(m.GetDamageSourceName())
		target := lookupCL(m.GetTargetName())
		inflictor := lookupCL(m.GetInflictorName())
		attTeam := int(m.GetAttackerTeam())
		tgtTeam := int(m.GetTargetTeam())

		switch clType {
		case dota.DOTA_COMBATLOG_TYPES_DOTA_COMBATLOG_DAMAGE:
			if m.GetIsTargetHero() && !m.GetIsTargetIllusion() && m.GetValue() > 0 {
				ownerNpc := resolveSummonOwner(attacker, damageSource)
				isSummon := ownerNpc != attacker && strings.HasPrefix(ownerNpc, "npc_dota_hero_")
				if inflictor == "" || inflictor == "dota_unknown" {
					if isSummon {
						inflictor = attacker
					} else if m.GetIsAttackerIllusion() {
						inflictor = "illusion"
					} else {
						inflictor = "attack"
					}
				}
				dmgBuf = append(dmgBuf, dmgEvent{
					t:         t,
					attacker:  ownerNpc,
					attTeam:   attTeam,
					target:    target,
					inflictor: inflictor,
					dmgType:   dmgTypeStr(m.GetDamageType()),
					amount:    int(m.GetValue()),
				})
				if len(dmgBuf) > 2500 {
					cut := t - 40.0
					idx := 0
					for idx < len(dmgBuf) && dmgBuf[idx].t < cut {
						idx++
					}
					if idx > 0 {
						dmgBuf = dmgBuf[idx:]
					}
				}
			}

		case dota.DOTA_COMBATLOG_TYPES_DOTA_COMBATLOG_ABILITY, dota.DOTA_COMBATLOG_TYPES_DOTA_COMBATLOG_ITEM:
			isItem := clType == dota.DOTA_COMBATLOG_TYPES_DOTA_COMBATLOG_ITEM
			castOwner := resolveSummonOwner(attacker, damageSource)
			isHeroOrSummon := (m.GetIsAttackerHero() && !m.GetIsAttackerIllusion()) || (castOwner != attacker && strings.HasPrefix(castOwner, "npc_dota_hero_"))
			if isHeroOrSummon && inflictor != "" && inflictor != "dota_unknown" {
				if strings.Contains(inflictor, "tpscroll") || strings.Contains(inflictor, "travel_boots") || strings.Contains(inflictor, "teleport") || inflictor == "wisp_relocate" || inflictor == "underlord_dark_portal" {
					pendingTps[castOwner] = pendingTp{rawT: t, key: inflictor}
				}
				castBuf = append(castBuf, castEvent{
					t:         t,
					attacker:  castOwner,
					target:    target,
					key:       inflictor,
					isItem:    isItem,
					isTargetH: m.GetIsTargetHero() && !m.GetIsTargetIllusion(),
				})
				if len(castBuf) > 1500 {
					cut := t - 35.0
					idx := 0
					for idx < len(castBuf) && castBuf[idx].t < cut {
						idx++
					}
					if idx > 0 {
						castBuf = castBuf[idx:]
					}
				}
			}

		case dota.DOTA_COMBATLOG_TYPES_DOTA_COMBATLOG_BUYBACK:
			// In Dota 2 Source 2, buyback player slot index (0..9) is stored in m.GetValue()
			pe := PointEvent{Time: int(math.Round(t)), Team: int(m.GetValue()), Label: "slot_" + fmt.Sprintf("%d", m.GetValue())}
			rawBuybacks = append(rawBuybacks, rawPtEntry{rawT: t, pe: pe})

		case dota.DOTA_COMBATLOG_TYPES_DOTA_COMBATLOG_DEATH:
			if target == "npc_dota_roshan" {
				pe := PointEvent{Time: int(math.Round(t)), Team: attTeam, Label: "roshan"}
				if roshanHasPos {
					pe.U = roshanU
					pe.V = roshanV
					pe.HasPos = true
				} else if u, v, ok := rawLocToUV(float64(m.GetLocationX()), float64(m.GetLocationY())); ok {
					pe.U = u
					pe.V = v
					pe.HasPos = true
				}
				rawRoshan = append(rawRoshan, rawPtEntry{rawT: t, pe: pe})
				return nil
			}
			if strings.Contains(target, "courier") {
				pe := PointEvent{Time: int(math.Round(t)), Team: tgtTeam, Label: target}
				if u, v, ok := rawLocToUV(float64(m.GetLocationX()), float64(m.GetLocationY())); ok {
					pe.U = u
					pe.V = v
					pe.HasPos = true
				} else if hp, ok := latestHeroPos[attacker]; ok {
					pe.U = hp.u
					pe.V = hp.v
					pe.HasPos = true
				}
				rawCouriers = append(rawCouriers, rawPtEntry{rawT: t, pe: pe})
				return nil
			}
			if m.GetIsTargetHero() && !m.GetIsTargetIllusion() && strings.HasPrefix(target, "npc_dota_hero_") {
				killerOwner := resolveSummonOwner(attacker, damageSource)
				kr := KillRecord{
					Killer:     killerOwner,
					KillerTeam: attTeam,
					Victim:     target,
					VictimTeam: tgtTeam,
				}
				if hp, ok := latestHeroPos[target]; ok {
					kr.U = hp.u
					kr.V = hp.v
					kr.HasPos = true
				} else if u, v, ok := rawLocToUV(float64(m.GetLocationX()), float64(m.GetLocationY())); ok {
					kr.U = u
					kr.V = v
					kr.HasPos = true
				}

				winStart := t - 15.0
				killerDmg := make(map[string]*DamageItem)
				assistDmg := make(map[string]*DamageItem)
				for _, de := range dmgBuf {
					if de.target != target || de.t < winStart || de.t > t+0.5 {
						continue
					}
					if de.attacker == target {
						continue
					}
					if de.attacker == killerOwner {
						key := de.inflictor + "|" + de.dmgType
						it, ok := killerDmg[key]
						if !ok {
							it = &DamageItem{Inflictor: de.inflictor, Type: de.dmgType}
							killerDmg[key] = it
						}
						it.Amount += de.amount
						it.Hits++
					} else if strings.HasPrefix(de.attacker, "npc_dota_hero_") {
						key := de.attacker + "|" + de.inflictor + "|" + de.dmgType
						it, ok := assistDmg[key]
						if !ok {
							it = &DamageItem{Inflictor: de.inflictor, Type: de.dmgType, Attacker: de.attacker}
							assistDmg[key] = it
						}
						it.Amount += de.amount
						it.Hits++
					}
				}
				for _, v := range killerDmg {
					kr.Damage = append(kr.Damage, *v)
				}
				sort.Slice(kr.Damage, func(i, j int) bool { return kr.Damage[i].Amount > kr.Damage[j].Amount })

				for _, v := range assistDmg {
					kr.AssistDamage = append(kr.AssistDamage, *v)
				}
				sort.Slice(kr.AssistDamage, func(i, j int) bool { return kr.AssistDamage[i].Amount > kr.AssistDamage[j].Amount })
				if len(kr.AssistDamage) > 10 {
					kr.AssistDamage = kr.AssistDamage[:10]
				}

				tgtAb := make(map[string]int)
				tgtIt := make(map[string]int)
				for _, ce := range castBuf {
					if ce.t < winStart || ce.t > t+0.5 {
						continue
					}
					if ce.attacker == killerOwner && ce.target == target {
						if ce.isItem {
							tgtIt[ce.key]++
						} else {
							tgtAb[ce.key]++
						}
					}
				}
				for k, c := range tgtAb {
					kr.Targeted = append(kr.Targeted, CastItem{Key: k, Count: c})
				}
				for k, c := range tgtIt {
					kr.Items = append(kr.Items, CastItem{Key: k, Count: c})
				}
				sort.Slice(kr.Targeted, func(i, j int) bool { return kr.Targeted[i].Count > kr.Targeted[j].Count })
				sort.Slice(kr.Items, func(i, j int) bool { return kr.Items[i].Count > kr.Items[j].Count })

				rawKills = append(rawKills, rawKillEntry{rawT: t, rec: kr})
			}
		}
		return nil
	})

	if err := p.Start(); err != nil && err != io.EOF {
		writeErr(*outPath, "parse replay: "+err.Error())
		os.Exit(1)
	}

	// Normalize all timestamps relative to game horn (gameStartTime)
	baseT := gameStartTime
	if baseT < 0 {
		baseT = 0
	}
	baseSec := int(math.Round(baseT))
	out.Duration = int(math.Round(maxGameTime - baseT))

	for _, rk := range rawKills {
		kr := rk.rec
		kr.Time = int(math.Round(rk.rawT - baseT))
		out.Kills = append(out.Kills, kr)
	}
	for _, rr := range rawRoshan {
		pe := rr.pe
		pe.Time = int(math.Round(rr.rawT - baseT))
		out.Roshan = append(out.Roshan, pe)
	}
	for _, rc := range rawCouriers {
		pe := rc.pe
		pe.Time = int(math.Round(rc.rawT - baseT))
		out.Couriers = append(out.Couriers, pe)
	}
	for _, rb := range rawBuybacks {
		pe := rb.pe
		pe.Time = int(math.Round(rb.rawT - baseT))
		out.Buybacks = append(out.Buybacks, pe)
	}
	for _, rt := range rawTeleports {
		ev := rt.ev
		ev.Time = int(math.Round(rt.rawT - baseT))
		if ev.Time < -90 {
			continue
		}
		out.Teleports = append(out.Teleports, ev)
	}
	for npc, pts := range rawTrackMap {
		tr := HeroTrack{Npc: npc, Team: heroTeamMap[npc], Pts: [][]int{}}
		for _, pt := range pts {
			rel := pt.rawSec - baseSec
			if rel < -90 {
				continue
			}
			tr.Pts = append(tr.Pts, []int{rel, pt.u1000, pt.v1000, pt.alive})
		}
		if len(tr.Pts) > 0 {
			out.Tracks = append(out.Tracks, tr)
		}
	}
	sort.Slice(out.Tracks, func(i, j int) bool { return out.Tracks[i].Npc < out.Tracks[j].Npc })

	writeJSON(*outPath, out)
}

func writeErr(path, msg string) {
	if path == "" {
		fmt.Fprintln(os.Stderr, msg)
		return
	}
	writeJSON(path, Output{OK: false, Error: msg})
}

func writeJSON(path string, v interface{}) {
	data, err := json.Marshal(v)
	if err != nil {
		fmt.Fprintln(os.Stderr, "marshal:", err)
		return
	}
	if err := os.WriteFile(path, data, 0644); err != nil {
		fmt.Fprintln(os.Stderr, "write:", err)
	}
}
