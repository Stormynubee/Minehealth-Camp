// Assemble the portable phone view from the same plan and sprites as Camp.
const fs = require('node:fs')
const read = file => fs.readFileSync(file, 'utf8')
const plan = JSON.stringify(JSON.parse(read('../src/plan.json'))).replaceAll('<', '\\u003c')
const portable = read('pocket.template.html')
 .replace('__PROFILE__', () => '$PROFILE$')
 .replace('__PLAN__', () => plan)
 .replace('__SYSTEM__', () => JSON.stringify(read('coach.txt')))
 .replace(/__ART_(room|cat\d)__/g, (_, n) =>
   'data:image/png;base64,' + fs.readFileSync((n==='room'?'res/':'../web/')+n+'.png').toString('base64'))
fs.writeFileSync('res/phone.html', portable)
fs.writeFileSync('Focusdesk.html', read('desk.template.html').replace('__PLAN__', () => plan))
