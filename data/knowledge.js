// База знаний Dota 2: профили всех 128 героев, контрпики, синергии, алиасы поиска и правила контр-предметов

window.DOTA_KNOWLEDGE = (() => {
  // Формат компактного профиля:
  // pos: позиции [1..5]
  // s: [ctrl, tf, push, early, late, phys, magic, surv] (1..10)
  // t: теги механик
  // ru: популярные русские алиасы для поиска
  const H = {
    "Abaddon": { pos:[3,4,5], s:[2,5,6,7,6,4,3,10], t:["save","heal","dispellable_buff","high_regen","tank","aura","anti_control","passive"], ru:["аба","абаддон"] },
    "Alchemist": { pos:[1,2], s:[5,5,7,5,8,8,2,8], t:["high_regen","heal","tank","armor_red","late_carry","early_push","waveclear","roshan","dispellable_buff"], ru:["алх","алхимик"] },
    "Ancient Apparition": { pos:[5,4], s:[5,7,2,5,6,1,8,2], t:["anti_heal","global","burst_magic","dot_magic","glass_cannon","kiteable","teamfight"], ru:["аа","аппарат","древний"] },
    "Anti-Mage": { pos:[1], s:[3,3,8,3,9,9,3,6], t:["escape","mobility","manaburn","splitpush","late_carry","weak_laner","anti_magic","high_armor","passive"], ru:["ам","антимаг","магина"] },
    "Arc Warden": { pos:[1,2], s:[5,5,9,4,10,9,7,3], t:["splitpush","late_carry","burst_magic","burst_phys","kiteable","glass_cannon","root","siege","single_target"], ru:["арк","варден","зет"] },
    "Axe": { pos:[3], s:[7,7,5,7,5,5,4,8], t:["initiation","bkb_pierce","tank","anti_illusion","armor_red","aoe_control","pickoff","anti_save","passive","blade_mail_user"], ru:["акс"] },
    "Bane": { pos:[5,4], s:[10,4,1,8,5,2,5,5], t:["bkb_pierce","single_target","channeled","lane_dominator","save","pickoff","instant_stun","anti_carry"], ru:["бейн"] },
    "Batrider": { pos:[2,3,4], s:[8,6,4,8,5,2,7,5], t:["initiation","bkb_pierce","mobility","pickoff","dot_magic","lane_dominator","single_target","dispellable_buff"], ru:["бат","батрайдер","мышь"] },
    "Beastmaster": { pos:[3,2], s:[8,6,9,8,5,6,3,7], t:["bkb_pierce","initiation","summons","early_push","roshan","aura","vision","pickoff","instant_stun"], ru:["бист","бистмастер"] },
    "Bex": { pos:[2,4,3], s:[6,6,4,7,6,3,8,5], t:["burst_magic","mobility","escape","pickoff","dot_magic","teamfight","mid_tempo"], ru:["бекс"] },
    "Bloodseeker": { pos:[1,2,3], s:[5,5,4,7,7,8,4,6], t:["anti_mobility","silence","high_regen","bkb_pierce","single_target","mid_tempo","pickoff","roshan","aoe_control"], ru:["бс","сикер","бладсикер"] },
    "Bounty Hunter": { pos:[4,3], s:[3,3,4,8,4,5,4,4], t:["invis","vision","pickoff","early_push","single_target","anti_invis","aura","gold"], ru:["бх","баунти","хант"] },
    "Brewmaster": { pos:[3], s:[7,8,7,6,6,5,5,8], t:["initiation","teamfight","tank","evasion","dispel","anti_illusion","mid_tempo","aoe_control","splitpush"], ru:["брю","панда","брюмастер"] },
    "Bristleback": { pos:[3,1], s:[2,5,7,8,7,7,4,10], t:["passive","tank","high_regen","lane_dominator","dot_magic","armor_red","mid_tempo","kiteable","roshan"], ru:["брист","бристл","еж","ежик"] },
    "Broodmother": { pos:[2,3,1], s:[2,4,10,9,6,8,3,6], t:["summons","early_push","splitpush","high_regen","mobility","roshan","lane_dominator","passive","siege"], ru:["бруда","мать","паучиха"] },
    "Centaur Warrunner": { pos:[3], s:[7,7,6,7,6,4,5,9], t:["initiation","tank","save","global","mobility","aoe_control","aura","teamfight"], ru:["кент","кентавр"] },
    "Chaos Knight": { pos:[1,3], s:[6,6,8,7,8,10,2,8], t:["illusions","burst_phys","tank","instant_stun","late_carry","armor_red","early_push","roshan","high_regen"], ru:["цк","хаос"] },
    "Chen": { pos:[5,4], s:[4,6,10,9,3,4,3,7], t:["summons","early_push","heal","save","global","aura","roshan","lane_dominator"], ru:["чен"] },
    "Clinkz": { pos:[1,2,4], s:[2,4,9,6,8,9,2,3], t:["invis","burst_phys","splitpush","mobility","summons","glass_cannon","roshan","pickoff","single_target"], ru:["клинкз","боник"] },
    "Clockwerk": { pos:[4,3,5], s:[8,6,2,8,4,3,5,7], t:["initiation","bkb_pierce","vision","pickoff","lane_dominator","tank","mobility","kiteable","aoe_control"], ru:["клок","клокверк"] },
    "Crystal Maiden": { pos:[5,4], s:[7,7,2,7,3,1,8,2], t:["channeled","root","burst_magic","dot_magic","glass_cannon","kiteable","aura","teamfight"], ru:["цм","цмка","мейден","кристал"] },
    "Dark Seer": { pos:[3], s:[5,9,7,7,7,3,6,7], t:["teamfight","initiation","mobility","aura","waveclear","anti_carry","dispellable_buff","escape","aoe_control"], ru:["дс","дарк сир","сир"] },
    "Dark Willow": { pos:[4,5,2], s:[7,7,2,7,7,4,8,5], t:["root","burst_magic","escape","aoe_control","teamfight","pickoff","single_target","dispellable_buff"], ru:["дв","виллоу","фея"] },
    "Dawnbreaker": { pos:[3,4,1], s:[6,7,6,8,6,7,4,8], t:["global","heal","save","teamfight","waveclear","tank","lane_dominator","mid_tempo","aoe_control"], ru:["дб","даун","даунбрейкер","рассвет"] },
    "Dazzle": { pos:[5,4,2], s:[3,5,5,8,6,4,3,9], t:["save","heal","armor_red","lane_dominator","anti_burst","dispellable_buff","roshan"], ru:["дазл","даззл"] },
    "Death Prophet": { pos:[2,3], s:[4,7,10,8,6,5,7,7], t:["early_push","silence","high_regen","heal","teamfight","roshan","siege","tank","dot_magic"], ru:["дп","профетка","дез профет"] },
    "Disruptor": { pos:[5,4], s:[8,8,2,6,6,1,6,3], t:["silence","aoe_control","teamfight","counter_init","anti_mobility","pickoff","vision","glass_cannon"], ru:["дисраптор","тралл","раптор"] },
    "Doom": { pos:[3,2], s:[7,6,5,6,7,5,6,8], t:["bkb_pierce","silence","break","single_target","tank","aura","anti_carry","dot_magic","pickoff"], ru:["дум"] },
    "Dragon Knight": { pos:[2,3,1], s:[6,6,8,7,7,7,4,9], t:["tank","instant_stun","early_push","high_regen","passive","waveclear","siege","initiation","roshan","mid_tempo"], ru:["дк","дракон","драгон найт"] },
    "Drow Ranger": { pos:[1,2], s:[4,5,8,5,9,10,2,2], t:["burst_phys","silence","late_carry","glass_cannon","kiteable","siege","armor_red","anti_tank","aura"], ru:["дровка","дроу","тракса"] },
    "Earth Spirit": { pos:[4,2,3], s:[8,7,2,8,4,2,6,6], t:["mobility","initiation","silence","aoe_control","save","pickoff","mid_tempo","dot_magic"], ru:["ерс","земеля","ес"] },
    "Earthshaker": { pos:[4,3,2], s:[9,10,4,5,6,5,8,5], t:["initiation","teamfight","instant_stun","anti_illusion","burst_magic","counter_init","aoe_control","waveclear"], ru:["шейкер","ес","ерш"] },
    "Elder Titan": { pos:[4,5,3], s:[6,8,3,7,7,6,6,6], t:["teamfight","anti_armor","aura","aoe_control","counter_init","vision","anti_illusion"], ru:["ет","титан","элдер"] },
    "Ember Spirit": { pos:[2,1], s:[6,7,6,7,8,6,7,6], t:["mobility","escape","root","burst_magic","waveclear","mid_tempo","anti_illusion","splitpush","teamfight"], ru:["эмбер","огонек"] },
    "Enchantress": { pos:[5,4,3], s:[3,4,7,9,6,7,2,6], t:["passive","heal","summons","lane_dominator","early_push","anti_phys","dispellable_buff","high_regen"], ru:["энча","коза"] },
    "Enigma": { pos:[3,4,5], s:[9,10,8,6,8,2,7,4], t:["bkb_pierce","channeled","teamfight","initiation","summons","early_push","aoe_control","roshan","anti_tank"], ru:["энигма"] },
    "Faceless Void": { pos:[1], s:[9,9,4,4,10,9,3,7], t:["bkb_pierce","teamfight","initiation","late_carry","escape","passive","weak_laner","aoe_control"], ru:["войд","фейслесс"] },
    "Grimstroke": { pos:[4,5], s:[7,7,4,6,6,1,7,3], t:["silence","save","single_target","teamfight","waveclear","glass_cannon","root","dispellable_buff","anti_mobility"], ru:["грим","гримстроук"] },
    "Gyrocopter": { pos:[1,4,2], s:[5,7,6,7,8,8,7,4], t:["teamfight","waveclear","burst_magic","burst_phys","anti_illusion","late_carry","glass_cannon","roshan"], ru:["гиро","гирыч","вертолет"] },
    "Hoodwink": { pos:[4,2,5], s:[6,6,5,7,7,6,7,5], t:["break","burst_magic","escape","mobility","waveclear","pickoff","glass_cannon","aoe_control","single_target"], ru:["белка","худвинк"] },
    "Huskar": { pos:[2,1,3], s:[3,4,7,10,5,7,5,9], t:["high_regen","heal","lane_dominator","passive","roshan","early_push","anti_magic","single_target","tank"], ru:["хуск","хускар"] },
    "Invoker": { pos:[2,4], s:[8,9,7,5,9,6,9,5], t:["teamfight","global","invis","burst_magic","waveclear","manaburn","silence","aoe_control","late_carry","splitpush"], ru:["инвокер","вока","инвок"] },
    "Io": { pos:[5,4], s:[1,5,5,7,8,3,3,10], t:["save","heal","high_regen","global","aura","dispellable_buff","anti_burst"], ru:["висп","ио","шар"] },
    "Jakiro": { pos:[5,4,3], s:[7,8,8,8,4,2,8,5], t:["early_push","siege","waveclear","dot_magic","teamfight","lane_dominator","aoe_control","kiteable"], ru:["джакиро","тхд","дракон"] },
    "Juggernaut": { pos:[1], s:[2,6,8,7,8,9,4,7], t:["heal","save","burst_phys","early_push","splitpush","roshan","waveclear","anti_magic","late_carry"], ru:["джаггер","джаг","юра","джаггернаут"] },
    "Keeper of the Light": { pos:[4,2,5], s:[4,6,6,7,5,1,8,4], t:["waveclear","burst_magic","heal","save","mobility","teamfight","glass_cannon","global"], ru:["котл","кипер"] },
    "Kez": { pos:[1,2], s:[5,6,5,6,9,9,3,6], t:["mobility","escape","silence","burst_phys","late_carry","high_regen","pickoff","passive"], ru:["кез","птица","кезик"] },
    "Kunkka": { pos:[2,3,4], s:[8,8,6,7,7,6,7,8], t:["initiation","teamfight","aoe_control","tank","waveclear","pickoff","counter_init","anti_mobility","dispellable_buff"], ru:["кунка","адмирал"] },
    "Largo": { pos:[4,3,5], s:[6,7,4,6,6,4,6,8], t:["tank","teamfight","aura","save","heal","aoe_control","lane_dominator","mid_tempo"], ru:["ларго","лягушка","жаба"] },
    "Legion Commander": { pos:[3,1,2], s:[8,4,6,7,8,9,2,8], t:["bkb_pierce","initiation","pickoff","save","heal","dispellable_buff","single_target","anti_mobility","late_carry","tank"], ru:["лц","легионка","легион"] },
    "Leshrac": { pos:[2,1,3], s:[5,8,10,8,7,2,10,6], t:["early_push","siege","waveclear","burst_magic","dot_magic","anti_illusion","teamfight","magic_core","tank"], ru:["леш","лешрак","конь"] },
    "Lich": { pos:[5,4], s:[6,8,3,8,4,1,8,5], t:["save","teamfight","burst_magic","lane_dominator","aoe_control","glass_cannon","kiteable","anti_phys"], ru:["лич"] },
    "Lifestealer": { pos:[1], s:[3,4,6,6,8,9,2,9], t:["anti_tank","anti_magic","high_regen","heal","tank","late_carry","roshan","passive","dispellable_buff","kiteable"], ru:["гуля","найкс","лайфстилер"] },
    "Lina": { pos:[2,1,4], s:[5,6,8,8,8,9,9,3], t:["burst_magic","burst_phys","waveclear","early_push","siege","glass_cannon","pickoff","kiteable","late_carry"], ru:["лина"] },
    "Lion": { pos:[5,4], s:[9,6,2,6,5,1,8,2], t:["instant_stun","burst_magic","manaburn","anti_illusion","pickoff","glass_cannon","kiteable","single_target","aoe_control"], ru:["лион"] },
    "Lone Druid": { pos:[1,2,3], s:[5,5,10,9,8,9,2,8], t:["summons","early_push","siege","roshan","tank","root","lane_dominator","late_carry","splitpush"], ru:["лд","друид","мишка"] },
    "Luna": { pos:[1], s:[4,7,9,5,9,10,5,5], t:["late_carry","early_push","waveclear","siege","roshan","burst_phys","glass_cannon","anti_illusion","aura"], ru:["луна"] },
    "Lycan": { pos:[3,1,2], s:[1,4,10,9,5,8,1,7], t:["summons","early_push","splitpush","mobility","roshan","aura","siege","mid_tempo"], ru:["ликан","волк"] },
    "Magnus": { pos:[3,2,4], s:[9,10,5,5,7,6,4,7], t:["bkb_pierce","initiation","teamfight","aoe_control","mobility","counter_init","dispellable_buff","anti_illusion"], ru:["магнус","маг"] },
    "Marci": { pos:[4,2,3,1], s:[7,6,4,9,6,7,3,7], t:["mobility","initiation","heal","save","lane_dominator","pickoff","burst_phys","mid_tempo","dispellable_buff"], ru:["марси"] },
    "Mars": { pos:[3,2], s:[8,9,5,7,6,6,6,8], t:["initiation","teamfight","aoe_control","tank","passive","waveclear","anti_phys","pickoff","counter_init"], ru:["марс"] },
    "Medusa": { pos:[1,2], s:[5,8,7,4,10,10,4,10], t:["late_carry","tank","anti_illusion","teamfight","siege","kiteable","weak_laner","bkb_pierce","splitpush","waveclear"], ru:["дуза","медуза"] },
    "Meepo": { pos:[2,1], s:[7,5,9,9,7,10,5,7], t:["summons","root","early_push","roshan","mobility","burst_phys","splitpush","mid_tempo","passive"], ru:["мипо","гео"] },
    "Mirana": { pos:[4,2,3,5], s:[5,6,5,7,6,6,6,5], t:["invis","global","escape","mobility","burst_magic","pickoff","waveclear","save"], ru:["мирана","потма","тигр"] },
    "Monkey King": { pos:[1,2,4], s:[6,7,5,8,7,9,3,6], t:["mobility","escape","lane_dominator","teamfight","vision","burst_phys","high_regen","pickoff","passive","aoe_control"], ru:["мк","манки","обезьяна"] },
    "Morphling": { pos:[1,2], s:[4,4,8,4,10,10,6,8], t:["late_carry","escape","mobility","burst_magic","burst_phys","high_regen","splitpush","single_target","roshan"], ru:["морф","морфлинг"] },
    "Muerta": { pos:[1,2,4], s:[5,7,6,5,9,6,9,7], t:["late_carry","magic_core","silence","burst_magic","anti_phys","teamfight","glass_cannon","kiteable","aoe_control"], ru:["муэрта","муерта"] },
    "Naga Siren": { pos:[1,4], s:[6,7,9,5,10,9,2,7], t:["illusions","bkb_pierce","root","splitpush","late_carry","teamfight","save","counter_init","waveclear"], ru:["нага","сирена"] },
    "Nature's Prophet": { pos:[1,3,4,5,2], s:[4,4,10,8,7,8,4,4], t:["global","splitpush","summons","early_push","root","siege","pickoff","roshan","glass_cannon"], ru:["фура","фурион","нп","профет"] },
    "Necrophos": { pos:[2,3,1], s:[5,7,6,7,7,2,8,9], t:["high_regen","heal","bkb_pierce","anti_tank","tank","magic_core","passive","teamfight","dispellable_buff"], ru:["некр","некрофос","некролит"] },
    "Night Stalker": { pos:[3,2], s:[7,6,5,8,6,7,4,8], t:["silence","aoe_control","vision","mobility","initiation","tank","mid_tempo","pickoff","anti_mobility"], ru:["нс","сталкер","найт сталкер"] },
    "Nyx Assassin": { pos:[4,2,5], s:[7,5,2,6,6,2,9,5], t:["invis","burst_magic","manaburn","anti_magic","break","pickoff","initiation","vision","single_target"], ru:["никс","жук"] },
    "Ogre Magi": { pos:[5,4,3], s:[6,4,4,9,5,3,6,8], t:["tank","lane_dominator","burst_magic","dispellable_buff","single_target","aura","pickoff"], ru:["огр","огр маги"] },
    "Omniknight": { pos:[3,5,4], s:[1,6,5,7,5,5,3,10], t:["save","heal","anti_phys","dispellable_buff","tank","lane_dominator","anti_burst"], ru:["омни","омник","омнинайт"] },
    "Oracle": { pos:[5,4], s:[4,5,3,7,6,1,6,10], t:["save","heal","dispel","anti_magic","root","single_target","glass_cannon","kiteable","anti_burst"], ru:["оракл"] },
    "Outworld Devourer": { pos:[2,1,4], s:[6,7,3,8,8,7,9,5], t:["save","burst_magic","anti_tank","lane_dominator","manaburn","magic_core","teamfight","single_target"], ru:["од","девоурер","дестроер"] },
    "Pangolier": { pos:[2,3,4], s:[8,9,6,7,7,5,6,7], t:["initiation","teamfight","mobility","aoe_control","armor_red","waveclear","escape","anti_illusion","mid_tempo"], ru:["панго","пангольер","броненосец"] },
    "Phantom Assassin": { pos:[1], s:[2,4,6,4,9,10,1,5], t:["evasion","passive","burst_phys","late_carry","mobility","weak_laner","single_target","roshan","break_vulnerable"], ru:["па","фантомка","мортра"] },
    "Phantom Lancer": { pos:[1], s:[2,6,8,3,10,9,3,7], t:["illusions","manaburn","escape","late_carry","weak_laner","splitpush","high_armor","passive"], ru:["пл","лансер","фантом лансер"] },
    "Phoenix": { pos:[4,3,5], s:[5,9,4,6,7,1,9,7], t:["teamfight","dot_magic","heal","save","escape","anti_phys","anti_tank","aoe_control","vision"], ru:["феникс","птица","курица"] },
    "Primal Beast": { pos:[3,2,4], s:[8,8,6,8,6,5,7,9], t:["initiation","bkb_pierce","tank","mobility","aoe_control","burst_magic","lane_dominator","mid_tempo","waveclear"], ru:["праймал","бист","динозавр"] },
    "Puck": { pos:[2,3], s:[8,8,5,7,7,3,8,6], t:["escape","mobility","silence","aoe_control","initiation","teamfight","waveclear","splitpush","pickoff","anti_mobility"], ru:["пак"] },
    "Pudge": { pos:[4,5,3,2], s:[7,5,3,7,6,3,6,9], t:["bkb_pierce","tank","initiation","pickoff","save","single_target","passive","high_regen","magic_core"], ru:["пудж","мясник","бутчер"] },
    "Pugna": { pos:[4,5,2], s:[2,6,9,9,4,1,8,5], t:["early_push","siege","save","heal","burst_magic","anti_magic","anti_phys","glass_cannon","dispellable_buff"], ru:["пугна"] },
    "Queen of Pain": { pos:[2,3], s:[4,7,5,8,7,5,9,5], t:["mobility","escape","burst_magic","bkb_pierce","lane_dominator","teamfight","mid_tempo","pickoff","waveclear"], ru:["квопа","акаша","королева"] },
    "Razor": { pos:[1,2,3], s:[2,6,7,9,7,8,6,8], t:["anti_carry","lane_dominator","tank","mid_tempo","early_push","waveclear","dispellable_buff","roshan","anti_phys"], ru:["разор","рейзор"] },
    "Riki": { pos:[1,4,2], s:[4,5,3,5,7,8,2,4], t:["invis","silence","mobility","escape","pickoff","burst_phys","aoe_control","anti_mobility","glass_cannon"], ru:["рики","рикимару"] },
    "Ring Master": { pos:[4,5], s:[7,7,3,7,5,2,7,5], t:["save","teamfight","aoe_control","pickoff","glass_cannon","dispellable_buff","anti_burst","mid_tempo"], ru:["рингмастер","ринг","клоун","циркач"] },
    "Rubick": { pos:[4,5,2], s:[7,6,3,6,6,1,8,3], t:["instant_stun","save","counter_init","burst_magic","pickoff","glass_cannon","single_target","teamfight"], ru:["рубик","рубэн"] },
    "Sand King": { pos:[3,2,4], s:[7,9,6,6,6,3,9,6], t:["invis","initiation","teamfight","waveclear","aoe_control","anti_illusion","burst_magic","mobility","escape"], ru:["ск","сенд кинг","скорп","скорпион"] },
    "Shadow Demon": { pos:[5,4], s:[6,6,3,7,7,3,6,5], t:["save","dispel","break","anti_carry","anti_illusion","single_target","counter_init","burst_magic","illusions"], ru:["шд","сд","демон"] },
    "Shadow Fiend": { pos:[1,2], s:[4,7,8,8,8,9,8,3], t:["burst_magic","burst_phys","waveclear","armor_red","early_push","roshan","glass_cannon","kiteable","late_carry"], ru:["сф","финд","невер"] },
    "Shadow Shaman": { pos:[5,4], s:[10,6,9,7,4,2,6,2], t:["instant_stun","channeled","early_push","siege","pickoff","glass_cannon","single_target","kiteable","roshan"], ru:["шаман","раста","шш"] },
    "Silencer": { pos:[5,4,2], s:[6,8,3,7,7,6,6,3], t:["silence","global","teamfight","counter_init","anti_magic","glass_cannon","kiteable","lane_dominator","stat_steal"], ru:["сало","сайленсер"] },
    "Skywrath Mage": { pos:[4,5,2], s:[5,4,2,9,5,1,10,1], t:["silence","burst_magic","lane_dominator","pickoff","glass_cannon","kiteable","single_target","dot_magic"], ru:["скай","скайврас","петух","см"] },
    "Slardar": { pos:[3,4,1,2], s:[7,5,6,7,7,9,2,8], t:["armor_red","anti_invis","roshan","initiation","mobility","tank","pickoff","passive","bkb_pierce","vision"], ru:["слардар","селедка","рыба"] },
    "Slark": { pos:[1], s:[5,4,5,5,9,8,3,7], t:["escape","mobility","invis","high_regen","passive","stat_steal","root","late_carry","pickoff","dispellable_buff"], ru:["сларк","рыба","лягушка"] },
    "Snapfire": { pos:[4,5,2], s:[6,8,6,7,7,7,8,5], t:["teamfight","save","burst_magic","waveclear","aoe_control","siege","early_push","mobility","anti_illusion"], ru:["бабка","снеп","снепфаер"] },
    "Sniper": { pos:[1,2], s:[2,5,8,6,9,10,4,2], t:["late_carry","siege","glass_cannon","kiteable","burst_phys","waveclear","vision","defensive"], ru:["снайпер","снайп","дед"] },
    "Spectre": { pos:[1], s:[2,6,4,3,10,8,5,9], t:["global","late_carry","tank","passive","weak_laner","pickoff","anti_backline","teamfight"], ru:["спектра","спека"] },
    "Spirit Breaker": { pos:[4,3,2], s:[8,6,3,8,5,5,5,8], t:["bkb_pierce","global","initiation","mobility","tank","pickoff","anti_mobility","aoe_control","passive"], ru:["бара","баратрум","сб","корова"] },
    "Storm Spirit": { pos:[2], s:[7,6,4,6,9,6,9,5], t:["mobility","escape","burst_magic","pickoff","late_carry","initiation","waveclear","anti_backline","mid_tempo"], ru:["шторм","шс"] },
    "Sven": { pos:[1], s:[7,7,8,5,9,10,2,8], t:["burst_phys","anti_illusion","waveclear","initiation","late_carry","early_push","roshan","aura","aoe_control","kiteable"], ru:["свен"] },
    "Techies": { pos:[4,5,2], s:[6,6,6,7,5,2,9,3], t:["burst_magic","silence","waveclear","aoe_control","defensive","pickoff","mobility","glass_cannon"], ru:["течис","минер","техас"] },
    "Templar Assassin": { pos:[1,2], s:[2,4,9,8,8,10,2,6], t:["burst_phys","roshan","armor_red","early_push","invis","waveclear","siege","mid_tempo","dispellable_buff"], ru:["та","темпларка","ланая"] },
    "Terrorblade": { pos:[1], s:[2,5,10,4,10,10,2,6], t:["illusions","late_carry","early_push","siege","splitpush","roshan","weak_laner","high_armor","save"], ru:["тб","террор","террорблейд"] },
    "Tidehunter": { pos:[3], s:[8,10,6,7,6,5,5,10], t:["initiation","teamfight","tank","passive","armor_red","aoe_control","early_push","roshan","counter_init","anti_phys"], ru:["тайд","арбуз","тайдхантер"] },
    "Timbersaw": { pos:[3,2], s:[2,7,6,8,7,3,9,10], t:["tank","high_regen","passive","anti_tank","mobility","escape","waveclear","magic_core","lane_dominator","mid_tempo"], ru:["тимбер","пила"] },
    "Tinker": { pos:[2,4,5], s:[4,6,6,6,8,1,9,5], t:["global","save","heal","burst_magic","waveclear","splitpush","evasion","glass_cannon","defensive"], ru:["тинкер"] },
    "Tiny": { pos:[2,1,4,3], s:[7,7,8,7,8,9,8,7], t:["burst_magic","burst_phys","initiation","early_push","siege","waveclear","tank","pickoff","aoe_control"], ru:["тини","камень"] },
    "Treant Protector": { pos:[5,4,3], s:[7,8,4,8,4,4,4,7], t:["bkb_pierce","heal","save","invis","teamfight","lane_dominator","aoe_control","defensive","root"], ru:["трент","дерево"] },
    "Troll Warlord": { pos:[1], s:[3,4,9,6,9,10,1,8], t:["late_carry","roshan","early_push","root","high_regen","burst_phys","passive","kiteable","lane_dominator"], ru:["тролль","тролл"] },
    "Tusk": { pos:[4,3,5,2], s:[7,6,3,8,4,5,5,6], t:["bkb_pierce","save","initiation","pickoff","lane_dominator","mobility","anti_burst"], ru:["таск","тускар","морж"] },
    "Underlord": { pos:[3], s:[6,8,8,8,6,4,6,9], t:["tank","waveclear","root","global","aura","early_push","defensive","anti_phys","aoe_control"], ru:["андер","андерлорд","питлорд"] },
    "Undying": { pos:[5,4,3], s:[2,8,6,10,3,3,4,9], t:["lane_dominator","teamfight","heal","tank","early_push","roshan","high_regen","anti_tank"], ru:["зомби","андаинг","дирг"] },
    "Ursa": { pos:[1], s:[3,4,8,8,8,10,1,7], t:["roshan","burst_phys","lane_dominator","anti_tank","passive","kiteable","mid_tempo","dispellable_buff","early_push"], ru:["урса","медведь"] },
    "Vengeful Spirit": { pos:[5,4,3,1], s:[6,5,5,7,6,6,4,6], t:["bkb_pierce","save","armor_red","aura","instant_stun","pickoff","initiation","roshan"], ru:["венга","вс"] },
    "Venomancer": { pos:[4,5,3], s:[4,7,7,9,4,2,8,4], t:["dot_magic","anti_heal","lane_dominator","early_push","vision","teamfight","glass_cannon","kiteable"], ru:["веник","вено","веномансер"] },
    "Viper": { pos:[2,3,1], s:[4,5,6,10,5,6,7,7], t:["break","lane_dominator","dot_magic","bkb_pierce","anti_passive","tank","anti_magic","mid_tempo","kiteable"], ru:["вайпер","випер"] },
    "Visage": { pos:[2,3,4], s:[5,5,10,9,6,8,5,8], t:["summons","early_push","roshan","burst_magic","tank","passive","siege","mid_tempo"], ru:["визаж"] },
    "Void Spirit": { pos:[2,3], s:[6,7,4,7,7,6,8,6], t:["mobility","escape","burst_magic","initiation","silence","pickoff","mid_tempo","teamfight","waveclear"], ru:["войд спирит","вс","спирит"] },
    "Warlock": { pos:[5,4], s:[6,9,7,7,5,4,7,6], t:["bkb_pierce","teamfight","heal","summons","early_push","aoe_control","channeled","glass_cannon"], ru:["варлок"] },
    "Weaver": { pos:[1,4,2], s:[1,3,6,7,8,9,2,5], t:["invis","escape","mobility","armor_red","splitpush","burst_phys","late_carry","roshan","glass_cannon"], ru:["вивер","жук"] },
    "Windranger": { pos:[2,3,4,1], s:[6,5,7,7,7,9,5,6], t:["evasion","escape","mobility","burst_phys","pickoff","single_target","roshan","dispellable_buff","mid_tempo"], ru:["вр","врка","виндра","виндрангер"] },
    "Winter Wyvern": { pos:[5,4,2], s:[7,8,4,6,6,3,7,8], t:["bkb_pierce","save","heal","counter_init","anti_phys","anti_illusion","teamfight","waveclear","aoe_control"], ru:["виверна","вв"] },
    "Witch Doctor": { pos:[5,4], s:[6,8,4,8,6,6,7,3], t:["channeled","heal","teamfight","aoe_control","burst_magic","bkb_pierce","glass_cannon","pickoff"], ru:["вд","доктор","вич доктор"] },
    "Wraith King": { pos:[1,3], s:[5,5,7,6,8,9,2,10], t:["tank","summons","instant_stun","late_carry","aura","early_push","roshan","passive","kiteable"], ru:["вк","папич","леорик","рейс кинг"] },
    "Zeus": { pos:[2,4,5], s:[2,7,3,7,7,1,10,3], t:["global","burst_magic","vision","anti_invis","glass_cannon","kiteable","waveclear","anti_tank"], ru:["зевс"] }
  };

  // Курируемые пары синергии [heroA, heroB, вес (1-3), причина]
  const SYNERGY_PAIRS = [
    ["Faceless Void", "Skywrath Mage", 3, "Mystic Flare в Chronosphere мгновенно стирает любую цель"],
    ["Faceless Void", "Jakiro", 3, "Macropyre и Ice Path идеально ложатся в купол"],
    ["Faceless Void", "Invoker", 3, "Cataclysm + Meteor в Chronosphere дают колоссальный AoE-урон"],
    ["Faceless Void", "Witch Doctor", 3, "Death Ward безопасно наносит максимум урона по куполу"],
    ["Faceless Void", "Snapfire", 3, "Mortimer Kisses накрывают всю Chronosphere"],
    ["Faceless Void", "Phoenix", 2, "Supernova в связке с куполом выигрывает любой тимфайт"],
    ["Faceless Void", "Lich", 2, "Chain Frost прыгает внутри Chronosphere без шанса разбежаться"],
    ["Magnus", "Sven", 3, "Empower разгоняет фарм и сплеш Sven, RP собирает врагов под один удар"],
    ["Magnus", "Phantom Assassin", 3, "Empower дает бесплатный cleave и урон для быстрого сноуболла PA"],
    ["Magnus", "Juggernaut", 2, "Empower усиливает фарм и Omnislash по куче героев в RP"],
    ["Magnus", "Ursa", 2, "RP и Skewer компенсируют нехватку мобильности Ursa"],
    ["Magnus", "Enigma", 3, "Комбинация RP + Black Hole полностью ломает вражескую позицию"],
    ["Magnus", "Techies", 2, "Skewer и RP под мины"],
    ["Grimstroke", "Doom", 3, "Soulbind позволяет повесить два Doom за один файт"],
    ["Grimstroke", "Legion Commander", 3, "Soulbind удваивает Duel и контроль по целям"],
    ["Grimstroke", "Lich", 3, "Soulbind + Chain Frost + Sinister Gaze — смертельное комбо на линии и в драке"],
    ["Grimstroke", "Pugna", 2, "Soulbind позволяет высасывать жизнь сразу из двух целей"],
    ["Grimstroke", "Necrophos", 2, "Двойной Reaper's Scythe под Soulbind"],
    ["Grimstroke", "Batrider", 3, "Soulbind + Flaming Lasso увозят сразу двух героев"],
    ["Drow Ranger", "Vengeful Spirit", 3, "Ауры урона и Swap спасают хрупкую Drow от прыжков"],
    ["Drow Ranger", "Clockwerk", 2, "Clockwerk держит дистанцию и закрывает фронтлайн для Drow"],
    ["Drow Ranger", "Tusk", 2, "Snowball и Ice Shards спасают Drow от ближнего боя"],
    ["Io", "Gyrocopter", 3, "Классическая связка Tether + Flak Cannon с огромным темпом"],
    ["Io", "Tiny", 3, "Io разгоняет скорость атаки и живучесть Tiny для пуша и файта"],
    ["Io", "Bristleback", 3, "Неубиваемый танк под Tether и Overcharge"],
    ["Io", "Leshrac", 3, "Relocate-ганги и бесконечный сустейн для Leshrac"],
    ["Io", "Marci", 3, "Взрывной темп и хил через Tether на всей карте"],
    ["Dark Seer", "Enigma", 3, "Vacuum прямо в Black Hole — одно из сильнейших комбо в игре"],
    ["Dark Seer", "Sven", 2, "Vacuum стягивает врагов под стан и cleave Sven"],
    ["Dark Seer", "Earthshaker", 3, "Ion Shell для ранней игры и Vacuum под Echo Slam"],
    ["Dark Seer", "Spirit Breaker", 2, "Surge + Charge и Ion Shell на корове создают постоянное давление"],
    ["Dark Seer", "Leshrac", 2, "Surge решает проблемы мобильности и заводит Leshrac в драку"],
    ["Mars", "Phoenix", 3, "Arena of Blood не дает врагам сбежать от Supernova"],
    ["Mars", "Snapfire", 3, "Mortimer Kisses идеально накрывают всю арену Mars"],
    ["Mars", "Invoker", 3, "Arena закрывает врагов под Chaos Meteor и Cataclysm"],
    ["Mars", "Techies", 2, "Spear в мины и удержание внутри арены"],
    ["Mars", "Dark Willow", 2, "Dark Willow + Arena дают тонну контроля и урона"],
    ["Shadow Demon", "Luna", 3, "Disruption-иллюзии Luna сносят базу и вышки за секунды"],
    ["Shadow Demon", "Terrorblade", 2, "Дополнительные иллюзии и сейв для TB"],
    ["Shadow Demon", "Leshrac", 2, "Disruption идеально готовит Split Earth на 100% попадание"],
    ["Shadow Demon", "Mirana", 2, "Гарантированная Sacred Arrow в Disruption"],
    ["Bane", "Mirana", 3, "Nightmare гарантирует 5-секундную стрелу с начала игры"],
    ["Bane", "Pudge", 2, "Nightmare гарантирует Hook и доминирует линию"],
    ["Bane", "Kunkka", 2, "Nightmare под Torrent и Ghostship"],
    ["Shadow Shaman", "Ursa", 3, "Shackles и Hex дают Ursa убить любого героя с ранних минут"],
    ["Shadow Shaman", "Juggernaut", 2, "Shackles + Blade Fury гарантируют киллы на линии"],
    ["Shadow Shaman", "Lifestealer", 2, "Надежный контроль решает слабость Lifestealer к кайту"],
    ["Lifestealer", "Spirit Breaker", 3, "Infest + Charge — мгновенная доставка керри в любую точку карты"],
    ["Lifestealer", "Storm Spirit", 3, "Infest-бомба через Ball Lightning на бэклайн противника"],
    ["Lifestealer", "Puck", 2, "Безопасная доставка Infest прямо в центр вражеского строя"],
    ["Oracle", "Huskar", 3, "False Promise делает Huskar бессмертным на низком HP с максимальным уроном"],
    ["Dazzle", "Huskar", 3, "Shallow Grave + Berserker's Blood создают почти неконтримый пик силы"],
    ["Dazzle", "Terrorblade", 2, "Shallow Grave + Sunder переворачивают файты на минимальном HP"],
    ["Axe", "Skywrath Mage", 2, "Berserker's Call идеально удерживает цель под Mystic Flare"],
    ["Legion Commander", "Skywrath Mage", 3, "Duel + Mystic Flare гарантируют победу в дуэли с 6 уровня"],
    ["Legion Commander", "Invoker", 3, "Sun Strike под каждую Duel приносит бесплатный урон"],
    ["Legion Commander", "Oracle", 2, "Dispel и False Promise спасают LC и усиливают Duel"],
    ["Crystal Maiden", "Juggernaut", 2, "Frostbite + Blade Fury — одна из самых опасных линий в игре"],
    ["Crystal Maiden", "Ursa", 2, "Аура маны и Frostbite помогают Ursa сноуболлить линию"],
    ["Crystal Maiden", "Storm Spirit", 2, "Аура маны решает главную проблему Storm Spirit на старте"],
    ["Slardar", "Drow Ranger", 2, "Corrosive Haze умножает и без того огромный физ. урон Drow"],
    ["Slardar", "Phantom Assassin", 2, "Снятие брони позволяет PA ваншотать даже танков"],
    ["Slardar", "Weaver", 2, "Двойное снижение брони под быстрый Рошан и пиккоффы"],
    ["Tusk", "Centaur Warrunner", 2, "Snowball доставляет Centaur в упор под гарантированный Stomp"],
    ["Tusk", "Ursa", 2, "Tag Team + Snowball взрывают любую цель на линии"],
    ["Tusk", "Axe", 2, "Snowball + Ice Shards помогают Axe зайти в идеальный Call"],
    ["Undying", "Viper", 2, "Tombstone + Poison Attack полностью ломают вражескую линию"],
    ["Venomancer", "Viper", 2, "Тотальный контроль линии через яд и замедление"],
    ["Warlock", "Enigma", 3, "Fatal Bonds + Black Hole + Chaotic Offering — убойный AoE-тимфайт"],
    ["Warlock", "Spectre", 2, "Fatal Bonds + Dispersion и Haunt наносят колоссальный урон в замесе"],
    ["Pugna", "Necrophos", 2, "Двойной магический бурст и усиление от Decrepify"],
    ["Beastmaster", "Chen", 2, "Экстремально ранний темп и снос всех внешних вышек до 18 минуты"],
    ["Lycan", "Visage", 2, "Ауры и саммоны дают сокрушительный пуш в мидгейме"],
    ["Elder Titan", "Faceless Void", 3, "Earth Splitter идеально ложится в Chronosphere"],
    ["Elder Titan", "Morphling", 2, "Natural Order полностью обнуляет базовую броню под прокаст"],
    ["Clockwerk", "Invoker", 2, "Cogs + Sun Strike / Meteor ловят врагов без мобильности"],
    ["Tidehunter", "Invoker", 3, "Ravage накрывает всю команду под Meteor и Cataclysm"],
    ["Tidehunter", "Shadow Fiend", 2, "Ravage под Requiem of Souls"],
    ["Clockwerk", "Skywrath Mage", 2, "Power Cogs закрывают цель прямо под Mystic Flare"],
    ["Vengeful Spirit", "Slardar", 2, "Wave + Haze + Stun мгновенно стирают фронтлайн"],
    ["Chen", "Nature's Prophet", 2, "Тотальный снос вышек и глобальное давление"],
    ["Pudge", "Zeus", 2, "Усиление урона и контроль для Zeus"]
  ];

  // Курируемые контрпики [кто контрит, кого контрит, вес (1-3), причина]
  const COUNTER_PAIRS = [
    // Против иллюзий / суммонов
    ["Earthshaker", "Phantom Lancer", 3, "Echo Slam наказывает скопление иллюзий и стирает PL в замесе"],
    ["Earthshaker", "Naga Siren", 3, "Echo Slam и Enchant Totem быстро чистят иллюзии"],
    ["Earthshaker", "Chaos Knight", 3, "Echo Slam переворачивает драку против ультимейта CK"],
    ["Earthshaker", "Meepo", 3, "Echo Slam наносит смертельный урон по всем клонам Meepo"],
    ["Earthshaker", "Broodmother", 3, "Паучки превращаются в бесплатный ваншот с Echo Slam"],
    ["Sven", "Phantom Lancer", 3, "Cleave и Warcry полностью нейтрализуют иллюзии PL"],
    ["Sven", "Chaos Knight", 3, "Огромный AoE-урон с cleave сносит иллюзии за пару ударов"],
    ["Sven", "Naga Siren", 3, "Легко расчищает пачки иллюзий в лейте"],
    ["Sven", "Meepo", 2, "Cleave и стан бьют по всем клонам сразу"],
    ["Leshrac", "Phantom Lancer", 3, "Постоянный AoE-маг. урон моментально сжигает иллюзии"],
    ["Leshrac", "Naga Siren", 3, "Pulse Nova и Edict не дают Naga подойти к драке"],
    ["Leshrac", "Meepo", 2, "Сжигает клонов и не дает комфортно фармить"],
    ["Leshrac", "Broodmother", 3, "Мгновенно очищает паучков и контрит пуш"],
    ["Axe", "Phantom Lancer", 3, "Call + Counter Helix крутится бесконечно от атак иллюзий"],
    ["Axe", "Naga Siren", 2, "Helix быстро определяет и сносит иллюзии"],
    ["Axe", "Broodmother", 2, "Паучки разгоняют Counter Helix до максимума"],
    ["Sand King", "Phantom Lancer", 2, "Caustic Finale и Sand Storm наказывают ближние иллюзии"],
    ["Sand King", "Meepo", 2, "AoE-контроль и взрывы бьют сразу по всем клонам"],
    ["Dazzle", "Phantom Lancer", 1, "Снижение брони и сейвы против затяжных файтов"],
    ["Winter Wyvern", "Meepo", 3, "Winter's Curse заставляет клонов Meepo мгновенно убить друг друга"],
    ["Winter Wyvern", "Chaos Knight", 3, "Иллюзии CK уничтожают собственного героя в Winter's Curse"],
    ["Winter Wyvern", "Legion Commander", 3, "Cold Embrace полностью срывает вражескую Duel"],
    ["Winter Wyvern", "Troll Warlord", 3, "Cold Embrace и Curse идеально контрят физ. бурст Troll"],
    ["Winter Wyvern", "Ursa", 3, "Cold Embrace спасает союзника под Enrage и Overpower"],
    ["Winter Wyvern", "Sven", 2, "Curse обращает огромный урон Sven против его команды"],
    ["Winter Wyvern", "Phantom Assassin", 2, "Cold Embrace спасает саппортов и коров от ваншотов PA"],
    ["Grimstroke", "Broodmother", 2, "Stroke of Fate сносит всю армию пауков одним скиллом"],
    ["Ember Spirit", "Phantom Lancer", 3, "Sleight of Fist и Flame Guard быстро выжигают иллюзии"],
    ["Ember Spirit", "Meepo", 2, "Высокая мобильность и AoE-урон по клонам"],
    ["Pangolier", "Phantom Lancer", 2, "Swashbuckle и Rolling Thunder ломают построение иллюзий"],
    ["Elder Titan", "Meepo", 3, "Astral Spirit и Natural Order обнуляют всю броню клонов"],
    ["Elder Titan", "Terrorblade", 3, "Natural Order срезает огромную базовую броню TB в ноль"],
    ["Elder Titan", "Morphling", 3, "Лишает Morphling всей зеленой/базовой брони от ловкости"],
    ["Pugna", "Terrorblade", 2, "Nether Ward и Decrepify сильно ограничивают TB"],
    ["Lina", "Terrorblade", 2, "Магический бурст быстро пробивает тонкого по HP TB"],
    ["Lion", "Terrorblade", 2, "Hex и Mana Drain мгновенно уничтожают иллюзии"],
    ["Lion", "Medusa", 2, "Mana Drain сильно давит щит Medusa в ранней и мид игре"],
    ["Lion", "Morphling", 2, "Мгновенный Hex и палец не дают перекачаться в силу"],
    ["Shadow Demon", "Luna", 2, "Disruption создает копии Luna с ее же глейвами"],
    ["Shadow Demon", "Terrorblade", 2, "Disruption контрит Sunder и создает сильные иллюзии"],
    ["Shadow Demon", "Anti-Mage", 2, "Копии AM выжигают ману самому Anti-Mage"],
    ["Shadow Demon", "Spectre", 2, "Demonic Purge с Break выключает Dispersion"],
    ["Shadow Demon", "Bristleback", 3, "Demonic Purge отключает пассивку и снимает баффы"],
    ["Shadow Demon", "Phantom Assassin", 2, "Break и иллюзии с критами ломают PA"],
    ["Shadow Demon", "Omniknight", 3, "Purge снимает все защитные баффы Omniknight"],
    ["Shadow Demon", "Necrophos", 2, "Disruption спасает цель от Reaper's Scythe и Purge снимает Ghost Shroud"],

    // Против лечения и регена
    ["Ancient Apparition", "Huskar", 3, "Ice Blast полностью выключает хил и реген Huskar"],
    ["Ancient Apparition", "Alchemist", 3, "Ice Blast обнуляет главный плюс Chemical Rage"],
    ["Ancient Apparition", "Morphling", 3, "Запрещает перекачку HP вверх и мгновенно добивает Morphling"],
    ["Ancient Apparition", "Necrophos", 3, "Блокирует все лечение от Death Pulse и Reaper's Scythe"],
    ["Ancient Apparition", "Io", 3, "Полностью выключает связку Tether + Overcharge"],
    ["Ancient Apparition", "Abaddon", 3, "Не дает отхилиться и убивает порог Borrowed Time"],
    ["Ancient Apparition", "Timbersaw", 2, "Выключает реген от Reactive Armor"],
    ["Ancient Apparition", "Lifestealer", 2, "Лишает Feast и Infest лечения в ключевой драке"],
    ["Ancient Apparition", "Oracle", 3, "False Promise не лечит под эффектом Ice Blast"],
    ["Ancient Apparition", "Dazzle", 2, "Выключает лечение и наказывает Shallow Grave на 1 HP"],
    ["Ancient Apparition", "Bristleback", 2, "Останавливает отхил от спелл лайфстила и Bloodstone"],
    ["Ancient Apparition", "Undying", 2, "Блокирует Soul Rip и реген в драках"],
    ["Doom", "Huskar", 2, "Doom выключает хил и активные предметы Huskar"],
    ["Necrophos", "Huskar", 2, "Reaper's Scythe мгновенно добивает Huskar на низком HP"],
    ["Necrophos", "Alchemist", 2, "Процентный урон Heartstopper и Scythe стирают толстого Alchemist"],
    ["Necrophos", "Centaur Warrunner", 2, "Heartstopper и Scythe идеально наказывают высокий запас HP"],
    ["Necrophos", "Pudge", 2, "Чем больше HP у Pudge, тем больнее бьют Heartstopper и Scythe"],
    ["Necrophos", "Bristleback", 2, "Магический и процентный урон игнорируют физическую стойкость"],
    ["Necrophos", "Sven", 2, "Ghost Shroud и Scythe отлично справляются со Sven"],

    // Против пассивок (Break)
    ["Viper", "Bristleback", 3, "Nethertoxin отключает спину и превращает Bristleback в легкую цель"],
    ["Viper", "Huskar", 3, "Nethertoxin с Break выключает Berserker's Blood на ранних минутах"],
    ["Viper", "Phantom Assassin", 3, "Break выключает Blur и Coup de Grace"],
    ["Viper", "Spectre", 3, "Break отключает Dispersion и упрощает фокус Spectre"],
    ["Viper", "Timbersaw", 3, "Nethertoxin отключает Reactive Armor и плавит Timbersaw"],
    ["Viper", "Dragon Knight", 2, "Break снимает Dragon Blood и доминирует линию"],
    ["Viper", "Abaddon", 2, "Break отключает пассивную защиту и упрощает берст"],
    ["Viper", "Tidehunter", 2, "Выключает Kraken Shell в драке"],
    ["Viper", "Wraith King", 2, "Контролирует линию и лишает WK части выживаемости"],
    ["Viper", "Pudge", 2, "Break и замедление сжигают Pudge"],
    ["Hoodwink", "Bristleback", 2, "Sharpshooter накладывает Break с огромной дистанции"],
    ["Hoodwink", "Spectre", 2, "Break выключает Dispersion в ключевой драке"],
    ["Hoodwink", "Timbersaw", 2, "Break и мобильность помогают держать дистанцию от Timber"],
    ["Hoodwink", "Huskar", 2, "Break с большой дистанции срывает пик силы Huskar"],
    ["Nyx Assassin", "Spectre", 2, "Vendetta + Break выключают пассивку и взрывают саппортов рядом"],
    ["Nyx Assassin", "Bristleback", 2, "Mind Flare и Break наносят огромный урон"],

    // Против мобильности / эскейпов
    ["Bloodseeker", "Anti-Mage", 3, "Rupture полностью запирает Blink Anti-Mage"],
    ["Bloodseeker", "Storm Spirit", 3, "Rupture не дает Storm летать по драке"],
    ["Bloodseeker", "Slark", 3, "Thirst выключает реген ультимейта Slark на низком HP"],
    ["Bloodseeker", "Weaver", 3, "Rupture и Blood Rite контрят Shukuchi"],
    ["Bloodseeker", "Queen of Pain", 2, "Rupture сильно наказывает каждый Blink"],
    ["Bloodseeker", "Ember Spirit", 2, "Rupture останавливает Remnant и мобильность"],
    ["Bloodseeker", "Pangolier", 3, "Rupture жестко наказывает Rolling Thunder и Swashbuckle"],
    ["Bloodseeker", "Timbersaw", 2, "Rupture не дает кататься на Timber Chain"],
    ["Bloodseeker", "Spirit Breaker", 2, "Charge под Rupture убивает самого Spirit Breaker"],
    ["Axe", "Slark", 3, "Berserker's Call ловит Slark прямо внутри Shadow Dance"],
    ["Axe", "Anti-Mage", 2, "Мгновенный Blink + Call не дает AM среагировать"],
    ["Axe", "Phantom Assassin", 3, "Call + Blade Mail заставляют PA убить саму себя"],
    ["Axe", "Dazzle", 3, "Culling Blade пробивает Shallow Grave насквозь"],
    ["Axe", "Weaver", 2, "Мгновенная инициация до Time Lapse"],
    ["Legion Commander", "Anti-Mage", 3, "Duel не дает Anti-Mage нажать Blink и Counterspell"],
    ["Legion Commander", "Slark", 3, "Duel ловит Slark и выключает его пассивки и прыжки"],
    ["Legion Commander", "Ember Spirit", 3, "Мгновенный контроль против мобильного Ember"],
    ["Legion Commander", "Weaver", 3, "Duel запрещает использовать Time Lapse"],
    ["Legion Commander", "Storm Spirit", 3, "При наличии Blink Duel полностью выключает Storm"],
    ["Legion Commander", "Puck", 2, "Мгновенный Duel не дает уйти в Phase Shift"],
    ["Legion Commander", "Queen of Pain", 2, "Запирает QoP без возможности улететь"],
    ["Disruptor", "Slark", 2, "Static Storm и Kinetic Field ловят мобильного Slark"],
    ["Disruptor", "Storm Spirit", 3, "Glimpse и Static Storm стирают Storm Spirit"],
    ["Disruptor", "Anti-Mage", 3, "Glimpse возвращает после Blink, а Storm не дает улететь"],
    ["Disruptor", "Weaver", 2, "Glimpse возвращает после Shukuchi и закрывает в Static Storm"],
    ["Disruptor", "Ember Spirit", 2, "Glimpse возвращает обратно после Spirit Remnant"],
    ["Disruptor", "Tinker", 2, "Glimpse ловит Tinker прямо после телепорта"],
    ["Puck", "Anti-Mage", 2, "Dream Coil держит Anti-Mage на месте и запрещает Blink"],
    ["Puck", "Storm Spirit", 2, "Silence + Coil полностью останавливают Storm"],
    ["Puck", "Ember Spirit", 2, "Dream Coil блокирует Remnant"],
    ["Puck", "Queen of Pain", 2, "Silence и Coil ломают ее мобильность"],
    ["Puck", "Sniper", 2, "Легко добирается до бэклайна Sniper"],
    ["Night Stalker", "Puck", 3, "AoE-сайленс Crippling Fear не дает Puck нажать Phase Shift и Orb"],
    ["Night Stalker", "Storm Spirit", 3, "Неизбежный сайленс вблизи выключает Storm"],
    ["Night Stalker", "Ember Spirit", 3, "Преследует и не дает нажимать скиллы"],
    ["Night Stalker", "Anti-Mage", 2, "Ночное молчание не дает нажать Blink"],
    ["Night Stalker", "Sniper", 3, "Мгновенно закрывает дистанцию ночью через препятствия"],
    ["Night Stalker", "Tinker", 3, "Ночной вижн и сайленс легко ловят Tinker в деревьях"],
    ["Grimstroke", "Slark", 2, "Phantom's Embrace и Soulbind мешают играть свободно"],
    ["Grimstroke", "Ember Spirit", 2, "Долгое молчание против мобильного мага"],
    ["Skywrath Mage", "Storm Spirit", 2, "Мгновенный сайленс против влетов Storm"],
    ["Skywrath Mage", "Timbersaw", 2, "Огромный магический урон пробивает броню Timbersaw"],
    ["Skywrath Mage", "Ember Spirit", 2, "Мгновенное молчание и бурст по тонкому телу"],
    ["Skywrath Mage", "Anti-Mage", 2, "До BKB и Manta AM страдает от мгновенного сайленса"],
    ["Riki", "Storm Spirit", 2, "Smoke Screen запирает Storm и не дает улететь"],
    ["Riki", "Ember Spirit", 2, "Туман сильно мешает кастовать комбинации"],
    ["Riki", "Invoker", 2, "В тумане Invoker беспомощен без Force Staff / BKB"],
    ["Riki", "Anti-Mage", 2, "До Manta Riki постоянно убивает AM из тумана"],

    // Против ченелинг-ультимейтов и тимфайта
    ["Silencer", "Enigma", 3, "Global Silence сбивает Black Hole с любой точки карты"],
    ["Silencer", "Crystal Maiden", 3, "Мгновенно сбивает Freezing Field"],
    ["Silencer", "Witch Doctor", 2, "Срывает Death Ward на расстоянии"],
    ["Silencer", "Tidehunter", 2, "Ломает тайминг Ravage в командных драках"],
    ["Silencer", "Magnus", 2, "Global Silence мешает комбинировать RP и Skewer"],
    ["Silencer", "Puck", 2, "Не дает жать Phase Shift и Orb"],
    ["Silencer", "Timbersaw", 2, "Сильно душит постоянный спам Timbersaw"],
    ["Rubick", "Enigma", 3, "Легко ворует Black Hole и переворачивает игру"],
    ["Rubick", "Magnus", 2, "Telekinesis сбивает заход, крадет RP"],
    ["Rubick", "Jakiro", 2, "Ворует Ice Path и Macropyre с повышенным уроном"],
    ["Rubick", "Tidehunter", 2, "Почти всегда забирает Ravage"],
    ["Rubick", "Earthshaker", 2, "Украденный Fissure / Echo Slam очень опасен"],
    ["Vengeful Spirit", "Enigma", 3, "Nether Swap сбивает Black Hole сквозь BKB"],
    ["Vengeful Spirit", "Batrider", 3, "Swap спасает союзника прямо из Flaming Lasso"],
    ["Vengeful Spirit", "Faceless Void", 2, "Swap вытаскивает союзного кора из Chronosphere"],
    ["Vengeful Spirit", "Legion Commander", 2, "Swap сбивает темп и спасает от дуэли"],
    ["Shadow Demon", "Legion Commander", 3, "Disruption полностью тратит время вражеской Duel"],
    ["Shadow Demon", "Faceless Void", 3, "Disruption прячет фокус-цель прямо внутри Chronosphere"],
    ["Shadow Demon", "Batrider", 2, "Сейвит цель от Lasso"],
    ["Shadow Demon", "Necrophos", 3, "Полностью отменяет Reaper's Scythe"],
    ["Outworld Devourer", "Legion Commander", 3, "Astral Imprisonment спасает от любой вражеской Duel"],
    ["Outworld Devourer", "Necrophos", 2, "Astral полностью спасает от Reaper's Scythe"],
    ["Outworld Devourer", "Axe", 2, "Astral прерывает Call и забирает у Axe темп"],
    ["Outworld Devourer", "Timbersaw", 3, "Чистый урон Arcane Orb игнорирует всю броню Timbersaw"],
    ["Outworld Devourer", "Huskar", 2, "Чистый урон и сейв в Astral отлично бьют Huskar"],
    ["Oracle", "Necrophos", 3, "Fate's Edict и False Promise обнуляют Reaper's Scythe"],
    ["Oracle", "Dark Seer", 3, "Fortune's End снимает Ion Shell и Surge по области"],
    ["Oracle", "Batrider", 3, "Мгновенно снимает стаки Napalm и спасает от Lasso"],
    ["Oracle", "Legion Commander", 2, "Спасает цель в дуэли и хилит"],
    ["Oracle", "Ember Spirit", 2, "Purge снимает Flame Guard и ловит Fortune's End"],
    ["Oracle", "Ursa", 2, "Disarm и Purge снимают Overpower"],

    // Против инвиза
    ["Slardar", "Riki", 3, "Corrosive Haze полностью раскрывает Riki в драках"],
    ["Slardar", "Bounty Hunter", 3, "Не дает безопасно играть от Shadow Walk"],
    ["Slardar", "Clinkz", 3, "Подсвечивает Clinkz и сжигает его слабую броню"],
    ["Slardar", "Weaver", 3, "Снимает инвиз и быстро взрывает Weaver"],
    ["Slardar", "Nyx Assassin", 2, "Освещает Nyx и наказывает в ближнем бою"],
    ["Bounty Hunter", "Riki", 2, "Track полностью контрит невидимость Riki"],
    ["Bounty Hunter", "Clinkz", 2, "Track не дает Clinkz безнаказанно сплитить"],
    ["Bounty Hunter", "Weaver", 2, "Track раскрывает Shukuchi и помогает быстро добить"],
    ["Zeus", "Riki", 2, "True Sight от Lightning Bolt и ульт против инвизеров"],
    ["Zeus", "Bounty Hunter", 2, "Постоянный вижн по карте и чек невидимости"],
    ["Zeus", "Clinkz", 2, "Освещает карту и не дает Clinkz прятаться"],

    // Против танков / жирных коров
    ["Razor", "Lifestealer", 3, "Static Link выкачивает весь урон даже сквозь Rage"],
    ["Razor", "Ursa", 3, "Static Link выключает взрывной урон Ursa в драке"],
    ["Razor", "Sven", 3, "Вытягивает весь урон с God's Strength"],
    ["Razor", "Troll Warlord", 2, "Static Link и мобильность контрят Troll"],
    ["Razor", "Legion Commander", 2, "Static Link часто выигрывает вражескую Duel"],
    ["Razor", "Phantom Assassin", 2, "Static Link не миссует и выключает PA"],
    ["Timbersaw", "Dragon Knight", 3, "Чистый урон сжигает высокий армор DK"],
    ["Timbersaw", "Centaur Warrunner", 3, "Идеальный сжиратель силы против силовиков"],
    ["Timbersaw", "Pudge", 3, "Срезает огромную силу и не пробивается физ. уроном"],
    ["Timbersaw", "Sven", 2, "Reactive Armor и чистый урон отлично бьют Sven"],
    ["Timbersaw", "Chaos Knight", 3, "Легко переживает физ. урон и вырезает иллюзии чистым уроном"],
    ["Timbersaw", "Slardar", 2, "Высокий чистый урон и стойкость против физ. коров"],
    ["Lifestealer", "Pudge", 3, "Feast наносит тем больше урона, чем больше HP у Pudge"],
    ["Lifestealer", "Centaur Warrunner", 3, "Восстанавливает огромное количество HP от каждого удара"],
    ["Lifestealer", "Tidehunter", 2, "Rage игнорирует Ravage и Gush"],
    ["Lifestealer", "Underlord", 2, "Легко перебивает плотного оффлейнера"],
    ["Ursa", "Timbersaw", 2, "Fury Swipes перебивают реген от Reactive Armor"],
    ["Ursa", "Tidehunter", 2, "Быстро пробивает Kraken Shell на линии"],
    ["Ursa", "Pudge", 2, "Стирает толстых героев за пару секунд"],
    ["Ursa", "Lifestealer", 2, "Перебивает Lifestealer 1 на 1 в большинстве стадий игры"],

    // Против магов / сжигания маны
    ["Anti-Mage", "Medusa", 3, "Mana Break мгновенно сжигает щит Medusa"],
    ["Anti-Mage", "Storm Spirit", 3, "Mana Void взрывает Storm и всю его команду"],
    ["Anti-Mage", "Zeus", 3, "Counterspell и магическая защита делают AM кошмаром Zeus"],
    ["Anti-Mage", "Skywrath Mage", 2, "После Manta AM легко взрывает Skywrath через Mana Void"],
    ["Anti-Mage", "Leshrac", 3, "Mana Void наносит огромный урон в затяжном файте"],
    ["Anti-Mage", "Pugna", 2, "Большой запас маны превращается в смертельный ультимейт"],
    ["Anti-Mage", "Invoker", 2, "После Manta легко наказывает и сжигает ману Invoker"],
    ["Nyx Assassin", "Medusa", 3, "Mind Flare и Mana Burn бьют Medusa с огромной силой"],
    ["Nyx Assassin", "Outworld Devourer", 3, "Огромный интеллект OD превращается в ваншот с Mind Flare"],
    ["Nyx Assassin", "Invoker", 3, "Mind Flare и Carapace жестоко наказывают прокасты"],
    ["Nyx Assassin", "Zeus", 3, "Carapace возвращает глобальный урон, а Vendetta находит Zeus"],
    ["Nyx Assassin", "Pugna", 2, "Легко наказывает тонкого мага через Carapace"],
    ["Nyx Assassin", "Storm Spirit", 2, "Mind Flare бьет очень больно по запасу интеллекта Storm"],
    ["Nyx Assassin", "Tinker", 3, "Carapace сбивает комбинации и легко находит Tinker"],
    ["Pugna", "Skywrath Mage", 3, "Nether Ward убивает Skywrath от собственного ультимейта"],
    ["Pugna", "Leshrac", 3, "Постоянный спам Leshrac сжигает его о Nether Ward"],
    ["Pugna", "Zeus", 3, "Nether Ward наносит огромный ответный урон Zeus"],
    ["Pugna", "Storm Spirit", 2, "Nether Ward сильно наказывает полеты Storm"],
    ["Pugna", "Invoker", 2, "Высокие манакосты бьют Invoker больно о вард"],
    ["Pugna", "Tinker", 3, "Постоянный перезаряд убивает Tinker о Nether Ward"],
    ["Pugna", "Phantom Assassin", 2, "Decrepify спасает от критов PA в мидгейме"],
    ["Pugna", "Troll Warlord", 2, "Decrepify полностью выключает физ. атаки Troll"],

    // Доступ к бэклайну (против Sniper / Drow / Zeus / Tinker / Arc)
    ["Spirit Breaker", "Sniper", 3, "Charge of Darkness достает Sniper в любой позиции"],
    ["Spirit Breaker", "Drow Ranger", 3, "Не дает Drow спокойно стоять позади и расстреливать"],
    ["Spirit Breaker", "Nature's Prophet", 3, "Глобальный ответ на любой сплит-пуш Фуриона"],
    ["Spirit Breaker", "Tinker", 3, "Charge находит Tinker даже в деревьях с вижном"],
    ["Spirit Breaker", "Arc Warden", 2, "Легко сокращает дистанцию и срывает темп"],
    ["Spectre", "Sniper", 3, "Haunt/Shadow Step мгновенно отправляют Spectre прямо на Sniper"],
    ["Spectre", "Drow Ranger", 3, "Выключает пассивку Drow за счет ближнего боя"],
    ["Spectre", "Zeus", 3, "Постоянно находит и вырезает Zeus в тылу"],
    ["Spectre", "Tinker", 3, "Глобальный ульт достает Tinker где угодно"],
    ["Spectre", "Nature's Prophet", 2, "Быстрый ответ на сплит-пуш"],
    ["Storm Spirit", "Sniper", 3, "Мгновенно влетает на Sniper с любого расстояния"],
    ["Storm Spirit", "Drow Ranger", 3, "Отключает пассивку и взрывает Drow в бэклайне"],
    ["Storm Spirit", "Tinker", 3, "Прямой ответ на мобильного Tinker в деревьях"],
    ["Storm Spirit", "Zeus", 3, "Легко догоняет и убивает тонкого Zeus"],
    ["Clockwerk", "Sniper", 3, "Hookshot достает Sniper с огромного расстояния"],
    ["Clockwerk", "Drow Ranger", 2, "Ломает дистанцию и закрывает в Cogs"],
    ["Clockwerk", "Earthshaker", 2, "Battery Assault бесконечно сбивает долгие анимации ES"],
    ["Clockwerk", "Tinker", 2, "Rocket Flare дает вижн, а Hookshot ловит в лесах"],
    ["Clockwerk", "Zeus", 2, "Легко запирает Zeus без эскейпа"],
    ["Mars", "Drow Ranger", 2, "Arena отрезает Drow от команды и закрывает дистанцию"],
    ["Mars", "Sniper", 2, "Bulwark снижает урон от атак и Arena ловит Sniper"],
    ["Phantom Assassin", "Sniper", 2, "Phantom Strike мгновенно сокращает дистанцию"],
    ["Phantom Assassin", "Drow Ranger", 2, "Блинк выключает пассивку Drow"],
    ["Faceless Void", "Weaver", 2, "Chronosphere раскрывает и запирает невидимого Weaver"],
    ["Faceless Void", "Slark", 2, "Chronosphere ловит и раскрывает Slark"],
    ["Faceless Void", "Sniper", 2, "Time Walk + Chrono легко достают бэклайн"]
  ];

  // Правила подбора контр-предметов по тегам механик вражеского героя
  const TAG_ITEM_RULES = [
    { tag: "invis", items: [
      { key: "dust", prio: "must", who: "Саппорты и коры", why: "Обязателен на ранних гангах и в драках против невидимости" },
      { key: "ward_sentry", prio: "team", who: "Саппорты", why: "Контроль линий, объектов и защита от засад" },
      { key: "gem", prio: "sit", who: "Танк / Оффлейн", why: "Сильное вложение в мид-лейте, если команда держит преимущество" }
    ]},
    { tag: "illusions", items: [
      { key: "mjollnir", prio: "must", who: "Коры", why: "Молнии и щит на передовой мгновенно счищают иллюзии" },
      { key: "shivas_guard", prio: "team", who: "Оффлейн / Мид", why: "Снижает скорость атаки, лечение и помогает находить настоящего героя" },
      { key: "crimson_guard", prio: "sit", who: "Оффлейн", why: "Блокирует огромный объем физического урона от слабых ударов иллюзий" },
      { key: "radiance", prio: "sit", who: "Керри / Оффлейн", why: "Постоянный AoE-урон и промахи сильно ослабляют иллюзионистов" }
    ]},
    { tag: "summons", items: [
      { key: "crimson_guard", prio: "must", who: "Оффлейн", why: "Полностью срезает урон от саммонов и защищает вышки от пуша" },
      { key: "shivas_guard", prio: "sit", who: "Оффлейн / Мид", why: "AoE-замедление и урон счищают армию существ" },
      { key: "mjollnir", prio: "sit", who: "Керри", why: "Быстрая зачистка призванных юнитов и волн" }
    ]},
    { tag: "high_regen", items: [
      { key: "spirit_vessel", prio: "must", who: "Саппорт 4 / Оффлейн", why: "Режет весь реген и лечение цели — обязательный ранний предмет" },
      { key: "skadi", prio: "must", who: "Керри", why: "Стабильно снижает лечение в каждом обмене ударами в лейте" },
      { key: "shivas_guard", prio: "team", who: "Оффлейн / Мид", why: "Аура анти-хила работает сразу по всей команде противника" }
    ]},
    { tag: "heal", items: [
      { key: "spirit_vessel", prio: "team", who: "Саппорт 4 / Оффлейн", why: "Режет эффективность лечения и сейв-способностей" },
      { key: "shivas_guard", prio: "sit", who: "Оффлейн / Мид", why: "Массовое снижение восстановления HP в командном бою" }
    ]},
    { tag: "passive", items: [
      { key: "silver_edge", prio: "sit", who: "Коры", why: "Break отключает ключевые пассивные способности врага" }
    ]},
    { tag: "evasion", items: [
      { key: "monkey_king_bar", prio: "must", who: "Керри / Мид", why: "Пробивает уклонение и возвращает стабильный физический DPS" },
      { key: "bloodthorn", prio: "sit", who: "Мид / Керри", why: "True Strike и молчание для быстрого убийства цели" }
    ]},
    { tag: "burst_magic", items: [
      { key: "black_king_bar", prio: "must", who: "Коры", why: "Снижает маг. урон и дает иммунитет к большинству заклинаний" },
      { key: "pipe", prio: "team", who: "Оффлейн", why: "Массовый барьер спасает всю команду от взрывного прокаста" },
      { key: "glimmer_cape", prio: "team", who: "Саппорты", why: "Дешевый сейв союзников с маг. барьером и невидимостью" },
      { key: "mage_slayer", prio: "sit", who: "Мид / Керри", why: "Снижает урон от способностей цели на 40% в длительных драках" }
    ]},
    { tag: "dot_magic", items: [
      { key: "pipe", prio: "team", who: "Оффлейн", why: "Перекрывает периодический магический урон по команде" },
      { key: "eternal_shroud", prio: "sit", who: "Оффлейн / Мид", why: "Отличное сопротивление магии и регенерация маны под спамом" },
      { key: "mage_slayer", prio: "sit", who: "Керри / Мид", why: "Уменьшает урон всех периодических заклинаний" }
    ]},
    { tag: "burst_phys", items: [
      { key: "ghost", prio: "must", who: "Саппорты", why: "Спасает от мгновенных физических ваншотов в драке" },
      { key: "heavens_halberd", prio: "sit", who: "Оффлейн / Сапп 4", why: "Обезоруживает вражеского кора и выключает его на несколько секунд" },
      { key: "solar_crest", prio: "team", who: "Саппорты", why: "Щит и броня помогают пережить физический фокус" },
      { key: "blade_mail", prio: "sit", who: "Танк / Оффлейн", why: "Наказывает высокий физ. урон обратным уроном" }
    ]},
    { tag: "silence", items: [
      { key: "manta", prio: "must", who: "Керри", why: "Мгновенно снимает молчание без траты BKB" },
      { key: "lotus_orb", prio: "team", who: "Оффлейн / Сапп 4", why: "Снимает сайленс и негативные эффекты с любого союзника" },
      { key: "cyclone", prio: "sit", who: "Саппорты / Мид", why: "Бюджетный развеиватель молчания и сейв" },
      { key: "disperser", prio: "sit", who: "Керри (ловкость)", why: "Снимает дебаффы и дает ускорение для выхода из фокуса" }
    ]},
    { tag: "root", items: [
      { key: "force_staff", prio: "team", who: "Саппорты", why: "Выталкивает союзников из оцепенения и опасных зон" },
      { key: "manta", prio: "sit", who: "Керри", why: "Развеивает оцепенение одним нажатием" },
      { key: "lotus_orb", prio: "sit", who: "Оффлейн", why: "Диспел по союзникам в замесе" }
    ]},
    { tag: "mobility", items: [
      { key: "orchid", prio: "must", who: "Мид / Коры", why: "Закрывает эскейпы и не дает уйти со слабым HP" },
      { key: "sheepstick", prio: "must", who: "Мид / Оффлейн", why: "Мгновенный Hex не оставляет шансов нажать эскейп" },
      { key: "rod_of_atos", prio: "sit", who: "Сапп 4 / Мид", why: "Раннее оцепенение останавливает мобильных героев" },
      { key: "abyssal_blade", prio: "sit", who: "Керри / Оффлейн", why: "Стан сквозь BKB для жесткого фокуса цели" }
    ]},
    { tag: "escape", items: [
      { key: "orchid", prio: "sit", who: "Коры", why: "Мешает нажать защитные способности при ганге" },
      { key: "sheepstick", prio: "must", who: "Коры / Оффлейн", why: "Мгновенный контроль без задержки" },
      { key: "nullifier", prio: "sit", who: "Керри", why: "Снимает все сейв-предметы, мешающие добить цель" }
    ]},
    { tag: "dispellable_buff", items: [
      { key: "nullifier", prio: "must", who: "Керри", why: "Постоянно снимает щиты, Ghost, Glimmer и защитные баффы" },
      { key: "cyclone", prio: "sit", who: "Саппорты / Мид", why: "Снимает неприятный бафф и выигрывает время" }
    ]},
    { tag: "single_target", items: [
      { key: "sphere", prio: "sit", who: "Коры", why: "Блокирует опасный точечный ультимейт или контроль" },
      { key: "lotus_orb", prio: "team", who: "Оффлейн / Сапп 4", why: "Отражает направленные способности обратно во врага" }
    ]},
    { tag: "bkb_pierce", items: [
      { key: "aeon_disk", prio: "sit", who: "Саппорты / Коры", why: "Защищает от мгновенной смерти за контроль сквозь BKB" },
      { key: "wind_waker", prio: "sit", who: "Саппорты / Мид", why: "Спасает союзника прямо из фокуса и ультимейтов" },
      { key: "glimmer_cape", prio: "team", who: "Саппорты", why: "Усложняет доводку контроля и дает шанс пережить прокаст" }
    ]},
    { tag: "save", items: [
      { key: "nullifier", prio: "must", who: "Керри", why: "Выключает вражеские защитные предметы вроде Glimmer/Ghost/Force" }
    ]},
    { tag: "kiteable", items: [
      { key: "force_staff", prio: "team", who: "Саппорты", why: "Легко разрывает дистанцию против ближних коров" },
      { key: "hurricane_pike", prio: "sit", who: "Дальние коры", why: "Спасает при прыжке и дает безопасную дистанцию" }
    ]},
    { tag: "armor_red", items: [
      { key: "assault", prio: "team", who: "Оффлейн / Керри", why: "Компенсирует снижение брони аурой по всей команде" },
      { key: "shivas_guard", prio: "sit", who: "Оффлейн / Мид", why: "Дает много брони и замедляет атаки врага" }
    ]}
  ];

  // Точечные индивидуальные рекомендации предметов против самых знаковых героев
  const HERO_ITEM_OVERRIDES = {
    "Phantom Assassin": [
      { key: "monkey_king_bar", prio: "must", who: "Керри / Мид", why: "Пробивает уклонение Blur и критично против пассивки" },
      { key: "silver_edge", prio: "sit", who: "Керри", why: "Break отключает и уклонение, и критические удары" },
      { key: "ghost", prio: "must", who: "Саппорты", why: "Полностью защищает от ваншота с Blink + критов" },
      { key: "blade_mail", prio: "sit", who: "Оффлейн", why: "Заставляет PA убивать саму себя с критов" }
    ],
    "Huskar": [
      { key: "spirit_vessel", prio: "must", who: "Сапп 4 / Оффлейн", why: "Режет весь безумный реген Berserker's Blood" },
      { key: "heavens_halberd", prio: "must", who: "Оффлейн", why: "Обезоруживает Huskar в ключевом пике драки" },
      { key: "silver_edge", prio: "sit", who: "Коры", why: "Break отключает скорость атаки, реген и маг. защиту" },
      { key: "skadi", prio: "sit", who: "Керри", why: "Снижает восстановление здоровья и замедляет кайт" }
    ],
    "Bristleback": [
      { key: "silver_edge", prio: "must", who: "Коры", why: "Break выключает спину — главный способ убить Bristleback" },
      { key: "spirit_vessel", prio: "must", who: "Сапп 4 / Оффлейн", why: "Режет реген и спелл вампиризм" },
      { key: "magic_wand", prio: "team", who: "Все на линии", why: "Мгновенно заряжается от спама Quill Spray" },
      { key: "skadi", prio: "sit", who: "Керри", why: "Постоянный анти-хил в лейте" }
    ],
    "Phantom Lancer": [
      { key: "mjollnir", prio: "must", who: "Керри", why: "Лучший предмет для зачистки иллюзий и щита" },
      { key: "shivas_guard", prio: "must", who: "Оффлейн / Мид", why: "Снижает скорость, хил и подсвечивает настоящего PL" },
      { key: "crimson_guard", prio: "team", who: "Оффлейн", why: "Блокирует огромный урон от слабых ударов иллюзий" },
      { key: "radiance", prio: "sit", who: "Керри / Оффлейн", why: "Пассивное выжигание иллюзий и промахи" }
    ],
    "Storm Spirit": [
      { key: "orchid", prio: "must", who: "Мид / Коры", why: "Лучший ранний контроль мобильного Storm" },
      { key: "sheepstick", prio: "must", who: "Коры / Оффлейн", why: "Мгновенный Hex не дает улететь на Ball Lightning" },
      { key: "black_king_bar", prio: "team", who: "Коры", why: "Полностью защищает от Electric Vortex и прокаста" },
      { key: "pipe", prio: "sit", who: "Оффлейн", why: "Переживает командный маг. урон" }
    ],
    "Slark": [
      { key: "force_staff", prio: "must", who: "Саппорты", why: "Выталкивает союзников из Pounce" },
      { key: "orchid", prio: "sit", who: "Коры", why: "Ловит до нажатия Dark Pact / Shadow Dance" },
      { key: "ghost", prio: "sit", who: "Саппорты", why: "Спасает от быстрого фокуса и кражи статов" },
      { key: "sheepstick", prio: "must", who: "Коры / Мид", why: "Мгновенный дизейбл против Dark Pact" }
    ],
    "Legion Commander": [
      { key: "sphere", prio: "must", who: "Керри / Мид", why: "Ломает инициацию Blink + Duel" },
      { key: "aeon_disk", prio: "sit", who: "Саппорты / Коры", why: "Не дает отдать бесплатный урон с Duel" },
      { key: "heavens_halberd", prio: "sit", who: "Оффлейн / Сапп 4", why: "Сбивает Linken's или обезоруживает в драке" },
      { key: "blade_mail", prio: "sit", who: "Оффлейн", why: "Уравнивает размен уроном" }
    ],
    "Medusa": [
      { key: "diffusal_blade", prio: "must", who: "Керри / Ловкачи", why: "Выжигание маны напрямую уничтожает щит Medusa" },
      { key: "heavens_halberd", prio: "must", who: "Оффлейн", why: "Выключает Split Shot в главном тимфайте" },
      { key: "crimson_guard", prio: "team", who: "Оффлейн", why: "Снижает массовый урон Split Shot по команде" },
      { key: "disperser", prio: "sit", who: "Керри", why: "Апгрейд Diffusal для лейта с диспелом" }
    ],
    "Anti-Mage": [
      { key: "sheepstick", prio: "must", who: "Коры / Мид", why: "Мгновенный Hex не дает нажать Counterspell или Blink" },
      { key: "abyssal_blade", prio: "must", who: "Керри / Оффлейн", why: "Жесткий контроль сквозь BKB против сплит-пуша" },
      { key: "orchid", prio: "sit", who: "Мид / Коры", why: "Ловит Anti-Mage до покупки Manta Style" },
      { key: "black_king_bar", prio: "team", who: "Коры", why: "Защищает от Mana Void и сжигания маны" }
    ],
    "Necrophos": [
      { key: "nullifier", prio: "must", who: "Керри", why: "Снимает Ghost Shroud и не дает спастись в драке" },
      { key: "spirit_vessel", prio: "must", who: "Сапп 4 / Оффлейн", why: "Режет восстановление HP от пульсов и пассивки" },
      { key: "glimmer_cape", prio: "team", who: "Саппорты", why: "Маг. барьер спасает от смертельного Reaper's Scythe" },
      { key: "pipe", prio: "sit", who: "Оффлейн", why: "Снижает постоянный урон по команде" }
    ],
    "Timbersaw": [
      { key: "spirit_vessel", prio: "must", who: "Сапп 4 / Оффлейн", why: "Выключает сумасшедший реген Reactive Armor" },
      { key: "silver_edge", prio: "must", who: "Коры", why: "Break убирает всю броню и регенерацию" },
      { key: "orchid", prio: "sit", who: "Мид / Коры", why: "Не дает уехать на Timber Chain" },
      { key: "eternal_shroud", prio: "sit", who: "Оффлейн", why: "Переживает пилы и восполняет ману" }
    ],
    "Spectre": [
      { key: "silver_edge", prio: "must", who: "Коры", why: "Break выключает Dispersion и резко упрощает убийство" },
      { key: "spirit_vessel", prio: "sit", who: "Сапп 4", why: "Ослабляет выживаемость в затяжном бою" },
      { key: "force_staff", prio: "team", who: "Саппорты", why: "Разрывает дистанцию при Shadow Step" },
      { key: "black_king_bar", prio: "sit", who: "Коры", why: "Ограничивает урон от Desolate и Diffusal/Radi" }
    ],
    "Axe": [
      { key: "cyclone", prio: "must", who: "Саппорты / Мид", why: "Поднимает Axe в воздух после Call, спасая союзника" },
      { key: "wind_waker", prio: "sit", who: "Саппорты / Мид", why: "Вытаскивает любого союзника прямо из Berserker's Call" },
      { key: "force_staff", prio: "team", who: "Саппорты", why: "Помогает держать дистанцию и спасает от Call" },
      { key: "aeon_disk", prio: "sit", who: "Коры / Саппорты", why: "Предотвращает взрыв за 2 секунды Call + Blade Mail" }
    ],
    "Riki": [
      { key: "force_staff", prio: "must", who: "Саппорты", why: "Выталкивает из Smoke Screen — главный сейв от Riki" },
      { key: "dust", prio: "must", who: "Вся команда", why: "Обязателен на каждом выходе и в каждом замесе" },
      { key: "ward_sentry", prio: "team", who: "Саппорты", why: "Контроль линий и безопасного фарма" },
      { key: "black_king_bar", prio: "sit", who: "Коры", why: "Игнорирует немоту Smoke Screen в ключевой драке" }
    ],
    "Ursa": [
      { key: "force_staff", prio: "must", who: "Саппорты", why: "Простое и эффективное кайтирование Ursa" },
      { key: "ghost", prio: "must", who: "Саппорты", why: "Полностью сжигает время Overpower и Enrage" },
      { key: "cyclone", prio: "sit", who: "Саппорты / Мид", why: "Поднимает Ursa в воздух и срывает Enrage" },
      { key: "heavens_halberd", prio: "must", who: "Оффлейн", why: "Выключает Ursa из драки после окончания Enrage" }
    ],
    "Windranger": [
      { key: "monkey_king_bar", prio: "must", who: "Керри / Мид", why: "Пробивает уклонение Windrun" },
      { key: "nullifier", prio: "sit", who: "Керри", why: "Снимает Windrun и сейвы" },
      { key: "blade_mail", prio: "must", who: "Оффлейн", why: "Наказывает Focus Fire огромным обратным уроном" },
      { key: "ghost", prio: "sit", who: "Саппорты", why: "Защищает от полного залпа Focus Fire" }
    ],
    "Sniper": [
      { key: "blink", prio: "must", who: "Инициаторы / Коры", why: "Обязательный способ сократить дистанцию до Sniper" },
      { key: "blade_mail", prio: "sit", who: "Оффлейн", why: "Выжигает Sniper при попытке сфокусить танка" },
      { key: "heavens_halberd", prio: "sit", who: "Оффлейн", why: "Обезоруживает, если удалось дойти вплотную" },
      { key: "ghost", prio: "sit", who: "Саппорты", why: "Переживает фокус с большой дистанции" }
    ],
    "Doom": [
      { key: "sphere", prio: "must", who: "Коры", why: "Самый надежный блок внезапного Blink + Doom" },
      { key: "lotus_orb", prio: "team", who: "Оффлейн / Сапп 4", why: "Заставляет Doom рисковать получить свой же ультимейт" },
      { key: "aeon_disk", prio: "sit", who: "Саппорты", why: "Дает шанс пережить фокус под Doom" }
    ],
    "Batrider": [
      { key: "lotus_orb", prio: "must", who: "Оффлейн / Сапп 4", why: "Снимает стаки Napalm и отражает Lasso" },
      { key: "sphere", prio: "must", who: "Коры", why: "Блокирует инициацию Blink + Lasso" },
      { key: "magic_wand", prio: "team", who: "Линия против Bat", why: "Заряжается бесконечно от Sticky Napalm" },
      { key: "force_staff", prio: "sit", who: "Саппорты", why: "Помогает вытащить союзника от Firefly" }
    ],
    "Enigma": [
      { key: "black_king_bar", prio: "sit", who: "Коры", why: "Защищает от Malefice и Midnight Pulse (но не Black Hole)" },
      { key: "aeon_disk", prio: "sit", who: "Саппорты / Коры", why: "Помогает пережить Black Hole с нулевым уроном" },
      { key: "wind_waker", prio: "sit", who: "Саппорты / Мид", why: "Поднимает союзника прямо из центра Black Hole" }
    ],
    "Silencer": [
      { key: "manta", prio: "must", who: "Керри", why: "Мгновенно снимает Global Silence без траты BKB" },
      { key: "lotus_orb", prio: "must", who: "Оффлейн / Сапп 4", why: "Снимает Global Silence и Arcane Curse с ключевого кора" },
      { key: "cyclone", prio: "team", who: "Саппорты / Мид", why: "Бюджетный способ снять глобальное молчание" },
      { key: "black_king_bar", prio: "sit", who: "Коры", why: "Нажимается после Global Silence для снятия эффекта" }
    ],
    "Zeus": [
      { key: "pipe", prio: "must", who: "Оффлейн", why: "Спасает всю команду от глобального маг. урона" },
      { key: "eternal_shroud", prio: "sit", who: "Оффлейн / Мид", why: "Идеальная выживаемость против постоянного спама" },
      { key: "mage_slayer", prio: "sit", who: "Коры", why: "Сильно режет урон от всех кнопок Zeus" },
      { key: "infused_raindrop", prio: "team", who: "Линия / Саппорты", why: "Отлично смягчает урон в ранней игре" }
    ],
    "Faceless Void": [
      { key: "aeon_disk", prio: "must", who: "Саппорты / Коры", why: "Спасает от смерти внутри Chronosphere" },
      { key: "wind_waker", prio: "sit", who: "Саппорты / Мид", why: "Можно спасти союзника прямо внутри купола" },
      { key: "ghost", prio: "sit", who: "Саппорты", why: "Нажатый до купола спасает от убийства" },
      { key: "heavens_halberd", prio: "sit", who: "Оффлейн", why: "Обезоруживает Void вне купола" }
    ],
    "Morphling": [
      { key: "spirit_vessel", prio: "must", who: "Сапп 4 / Оффлейн", why: "Ломает перекачку HP вверх — критичный предмет" },
      { key: "skadi", prio: "sit", who: "Керри", why: "Урезает лайфстил и восстановление" },
      { key: "orchid", prio: "must", who: "Мид / Коры", why: "Запрещает перекачаться в силу при ганге" },
      { key: "sheepstick", prio: "must", who: "Коры / Мид", why: "Убивает за Hex до реакции через Attribute Shift" }
    ],
    "Pugna": [
      { key: "nullifier", prio: "must", who: "Керри", why: "Снимает Decrepify и не дает спрятаться в астрал" },
      { key: "black_king_bar", prio: "must", who: "Коры", why: "Защищает от Nether Ward и Life Drain" },
      { key: "mage_slayer", prio: "sit", who: "Коры", why: "Ослабляет урон взрывов и варда" }
    ]
  };

  // Готовые примеры драфтов для мгновенной демонстрации
  const PRESET_DRAFTS = [
    {
      id: "teamfight_vs_split",
      name: "Тимфайт vs Сплит-пуш",
      desc: "Классическое столкновение за Рошана и вышки",
      radiant: ["Faceless Void", "Invoker", "Mars", "Phoenix", "Oracle"],
      dire: ["Anti-Mage", "Storm Spirit", "Nature's Prophet", "Hoodwink", "Crystal Maiden"],
      bans: ["Ancient Apparition", "Silencer", "Shadow Demon", "Rubick"]
    },
    {
      id: "tempo_vs_late",
      name: "Темп vs Лейт",
      desc: "Раннее давление против сильного лейта на 40+ минуте",
      radiant: ["Ursa", "Death Prophet", "Beastmaster", "Tusk", "Chen"],
      dire: ["Medusa", "Sniper", "Tidehunter", "Earthshaker", "Winter Wyvern"],
      bans: ["Huskar", "Leshrac", "Enigma", "Doom"]
    },
    {
      id: "illusion_counter",
      name: "Проверка контрпиков",
      desc: "Драфт с сильными иллюзиями, регеном и инвизом",
      radiant: ["Phantom Lancer", "Huskar", "Bristleback", "Riki", "Io"],
      dire: ["Sven", "Viper", "Axe", "Slardar", "Ancient Apparition"],
      bans: ["Earthshaker", "Leshrac", "Necrophos", "Oracle"]
    }
  ];

  // Названия осей анализа
  const AXES = [
    { key: "ctrl", label: "Контроль" },
    { key: "tf", label: "Тимфайт" },
    { key: "push", label: "Пуш" },
    { key: "early", label: "Ранняя игра" },
    { key: "late", label: "Лейтгейм" },
    { key: "phys", label: "Физ. урон" },
    { key: "magic", label: "Маг. урон" },
    { key: "surv", label: "Сейв и жир" }
  ];

  const POS_LABELS = {
    1: "Керри",
    2: "Мид",
    3: "Оффлейн",
    4: "Четверка",
    5: "Пятерка"
  };

  // Автоматический профиль-запасной вариант (если вдруг появится новый герой)
  function getProfile(hero) {
    if (!hero) return null;
    if (H[hero.name]) return H[hero.name];
    const isCarry = hero.roles.includes("Carry");
    const isSup = hero.roles.includes("Support");
    const isNuke = hero.roles.includes("Nuker");
    const isDis = hero.roles.includes("Disabler");
    const isPush = hero.roles.includes("Pusher");
    const isDur = hero.roles.includes("Durable");
    const pos = isCarry ? [1, 2] : isSup ? [4, 5] : [3, 2];
    const tags = [];
    if (isDis) tags.push("aoe_control");
    if (isNuke) tags.push("burst_magic");
    if (isDur) tags.push("tank");
    if (isPush) tags.push("early_push");
    return {
      pos,
      s: [
        isDis ? 7 : 4,
        isNuke || isDis ? 6 : 4,
        isPush ? 8 : 4,
        6,
        isCarry ? 8 : 5,
        isCarry ? 8 : 4,
        isNuke ? 7 : 4,
        isDur ? 8 : 5
      ],
      t: tags,
      ru: []
    };
  }

  return {
    HERO_PROFILES: H,
    SYNERGY_PAIRS,
    COUNTER_PAIRS,
    TAG_ITEM_RULES,
    HERO_ITEM_OVERRIDES,
    PRESET_DRAFTS,
    AXES,
    POS_LABELS,
    getProfile
  };
})();
