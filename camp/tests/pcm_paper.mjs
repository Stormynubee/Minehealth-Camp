import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

const source = name => readFileSync(new URL('../src/' + name, import.meta.url))
const {quick} = await import('data:text/javascript;base64,' + source('rapid.js').toString('base64'))
const practice = JSON.parse(source('practice.json'))
const paper = JSON.parse(source('pcmPaper.json'))
const subjects = ['Physics', 'Maths', 'Chemistry']
const topic = q => q.subject + '|' + q.chapter
const expected = new Set(quick.filter(q => subjects.includes(q.subject)).map(topic))
assert.deepEqual(paper.map(topic).sort(), [...expected].sort(), 'One written question per PCM chapter')
const ids = new Set([...quick, ...practice].map(q => q.id))
const prompts = new Set([...quick, ...practice].map(q => q.prompt))
for (const q of paper) {
  assert.match(q.id, /^PCM[PMC]\d{2}$/)
  assert(!ids.has(q.id), q.id)
  ids.add(q.id)
  assert(!prompts.has(q.prompt), q.id)
  prompts.add(q.prompt)
  assert.deepEqual(q.choices, [], q.id)
  assert.notEqual(q.kind, 'MCQ')
  for (const field of ['kind', 'prompt', 'hint', 'example', 'tip', 'answer']) {
    assert.equal(typeof q[field], 'string', q.id + ' ' + field)
    assert(q[field].trim(), q.id + ' ' + field)
  }
  assert.equal(new Set([q.hint, q.example, q.tip, q.answer]).size, 4, q.id)
  assert(Number.isInteger(q.secs) && q.secs > 0, q.id)
  assert(Number.isInteger(q.marks) && q.marks >= 2 && q.marks <= 5, q.id)
  const points = q.answer.split('//')
  assert.equal(points.length, q.marks, q.id)
  for (const point of points) {
    assert.match(point, /\S.* \[1\]$/u, q.id)
    assert.equal(point.match(/\[\d+\]/g).length, 1, q.id)
  }
}

// Recompute results from the givens, keeping the precision used in the worked answers.
const answers = new Map(paper.map(q => [q.id, q.answer]))
function check(id, ...values) {
  for (const value of values) {
    const result = String(value).replace(/^-/, '−')
    assert(answers.get(id).includes(result), id + ' missing ' + result)
  }
}
const v = 1/(1/20 - 1/30)
check('PCMP01', v.toFixed() + ' cm', (-2*v/30).toFixed() + ' cm')
const spacing = 500e-9*2/0.0005*1000
check('PCMP02', spacing*4.5 + ' mm', spacing*4.5*3/4 + ' mm')
const current = 12/(1 + 3 + 1/(1/6 + 1/3))
check('PCMP03', current + ' A', 12-current + ' V', current**2 + ' W')
const radius = 1.67e-27*4e5/(1.6e-19*0.2)
check('PCMP04', radius.toFixed(4) + ' m', (2*Math.PI*radius/4e5*1e7).toFixed(2) + ' × 10⁻⁷ s')
const emf = 80*25e-4*0.5/0.05
check('PCMP05', emf + ' V', (emf/4).toFixed(2) + ' A')
const slope = (1.4-0.6)/2e14
check('PCMP06', (slope*1.6e15).toFixed(1) + ' × 10⁻³⁴', (7-0.6/slope/1e14).toFixed(1) + ' × 10¹⁴')
check('PCMP07', (1000*(5-0.7)**2/430).toFixed() + ' mW')
check('PCMP08', 9*(4/0.2-1/0.1) + ' V', (9*(4/0.2**2+1/0.1**2)).toFixed() + ' N/C')
check('PCMP09', 0.5*3*12**2*(1-1/4) + ' μJ')
const impedance = Math.hypot(30,60-20)
check('PCMP10', impedance + ' Ω', (100/impedance)**2*30 + ' W')
check('PCMP11', 90/3e8*1e7 + ' × 10⁻⁷ T')
const energy = 13.6*(1/4-1/16)
check('PCMP12', energy + ' eV', Math.round(1240/energy) + ' nm')
const binding = (2*(1.0073+1.0087)-4.0015)*931.5
check('PCMP13', binding.toFixed(2) + ' MeV', (binding/4).toFixed(2) + ' MeV')
check('PCMP14', (0.8*0.25*Math.sin(Math.PI/3)).toFixed(3) + ' N m')
check('PCMM21', '√' + (2**2+3**2+4**2))
check('PCMM22', 0.6*0.02+0.4*0.05)
check('PCMM25', 48/4*(48-2*48/4) + ' m²')
check('PCMM26', 2*(2*2**2-2**4/4) + ' square units')
check('PCMM28', 'maximum is ' + Math.max(...[[0,0],[4,0],[2,4],[0,6]].map(([x,y]) => 5*x+3*y)))
check('PCMC30', Math.round((0.2325/(1.86*(1.11/111)/0.2)-1)*50) + '%')
const voltage = 0.34+0.76-0.0591/2*Math.log10(0.10/0.010)
check('PCMC31', voltage.toFixed(5) + ' V', (-2*96500*voltage/1000).toFixed(1) + ' kJ/mol')
check('PCMC32', (0.693/(40/2)).toFixed(5) + ' min⁻¹', 20*Math.log2(1/0.125) + ' min')
check('PCMC38', Math.sqrt(5*7).toFixed(2) + ' BM')
console.log('PCM written practice passed for', expected.size, 'chapters')
