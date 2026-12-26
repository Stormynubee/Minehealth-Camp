// A fictitious study calendar for fresh installs and deterministic UI tests.
// Run node sample.cjs YYYY-MM-DD to shift the demo before a local build.
const fs = require('node:fs')
const start = new Date((process.argv[2] || '2026-12-25') + 'T00:00:00Z')
const subjects = ['Physics', 'Maths', 'Chemistry', 'Computer science']
const subjectsByDay = [
  ['Light and lenses', 'Coordinate geometry'],
  ['Chemical bonds', 'Writing a small program'],
  ['Energy and power', 'An introduction to probability'],
  ['Acids and bases', 'Searching a list']
]
const phases = ['Sketch the idea', 'Try a worked example', 'Solve a new question', 'Check the tricky steps', 'Practice from memory', 'Review or catch up']
const checks = [
  ['Which lens is thinner in the middle?', 'A concave lens.'],
  ['What holds the atoms together in a covalent bond?', 'One or more shared pairs of electrons.'],
  ['How do you calculate average power?', 'Divide the energy transferred by elapsed time.'],
  ['When can binary search be used on a list of numbers?', 'When the list is sorted.']
]
const days = Array.from({length:22}, (_, i) => {
  const date = new Date(start.getTime()+86400000*i).toISOString().slice(0,10)
  const pair = subjectsByDay[i % 4]
  const entries = []
  const count = i===5 || i===12 || i>=20 ? 5 : 6
  let startMinute=600
  function add(kind, minutes, name, extra = {}) {
    entries.push({id:'example-'+date+'-'+startMinute,kind,start:startMinute,end:startMinute+minutes,
      name,shortName:name,task:name,keep:false,optional:false,credit:0,ref:'',subject:'',...extra})
    startMinute+=minutes
  }
  for (let j=0;j<count;j++) {
    const optional = j===5 && i<17
    const topic = pair[j%2]
    add('study',90,topic+' / '+phases[j],{
      shortName:topic,subject:subjects[(i%2)*2+j%2],keep:j<2,optional,credit:90,
      task:optional?'Use this slot only if one core task needs a new home.':phases[j]+'. Save five minutes to write one question for tomorrow.'
    })
    if(j<count-1)add('break', [20,35,20,20,40][j],['Walk and stretch','Lunch','Rest your eyes','Water break','Dinner'][j])
  }
  return {date,brief:pair.join(' and '),note:'Example day · Keep the first two sessions and the breaks. Use a + slot to catch up on one missed task.',check:checks[i%4],entries}
})
fs.writeFileSync('src/plan.json',JSON.stringify(days)+'\n')
