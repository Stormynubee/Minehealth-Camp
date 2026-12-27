export const bosses=[
 {name:'Sir Cramsalot',place:'Cherry valley',art:'spring',hp:5,period:0,move:'Paper cut',line:'I ate the answer key.'},
 {name:'The Scroll Goblin',place:'Sunset falls',art:'panorama',hp:7,period:3,move:'Infinite scroll',line:'Just one more video…'},
 {name:'Professor Smug',place:'Stillwater Lake',art:'lake',hp:8,period:2,move:'Pop quiz',line:'Surely the proof is obvious.'},
 {name:'The Red Pen',place:'Moonlit cabin',art:'lodge',hp:10,period:3,move:'Final exam',line:'Where are your units?'}
]
export const moves=[
 {name:'Strike',cost:0,detail:'Hit for 1'},
 {name:'Shield',cost:1,detail:'Block a miss'},
 {name:'Starburst',cost:2,detail:'Hit for 3'}
]
export function danger(run){
 const foe=bosses[run.stage]
 return (foe.period&&run.turn%foe.period===0)||(run.stage===3&&run.hp<=4)?2:1
}
export function resolveTurn(run,move,right){
 const cost=moves[move].cost
 if(run.result||cost>run.energy)throw Error('Unavailable move')
 const damage=right?Math.min(run.hp,move===2?3:1):0
 const lost=right||move===1?0:Math.min(run.hearts,danger(run))
 const hp=run.hp-damage,hearts=run.hearts-lost
 const combo=right?run.combo+1:0
 return {...run,hp,hearts,combo,energy:Math.min(2,run.energy-cost+Number(right)),
  solved:run.solved+Number(right),best:Math.max(combo,run.best),
  result:{move,right,damage,lost},ended:!hp||!hearts}
}
