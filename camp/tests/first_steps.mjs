import assert from 'node:assert/strict'
import {quick} from '../src/rapid.js'
import {firstStep} from '../src/firstSteps.js'

const hints = new Set()
const examples = new Set()
function check(pair, label) {
  assert.deepEqual(Object.keys(pair).sort(), ['example', 'hint'])
  for (const value of Object.values(pair)) {
    assert.equal(typeof value, 'string', label)
    assert(value.trim() && value.length <= 180 && !/[\r\n]/.test(value), label)
  }
}

const generic = firstStep()
check(generic, 'unknown')
for (const q of [null, {}, {id: 'constructor', subject: '__proto__'}]) {
  assert.deepEqual(firstStep(q), generic)
}
for (const q of quick) {
  const original = structuredClone(q)
  const pair = firstStep(original)
  check(pair, q.id)
  assert.deepEqual(original, q)
  assert.deepEqual(firstStep(q), pair)
  const fallback = firstStep({subject: q.subject})
  check(fallback, q.subject)
  assert.notDeepEqual(fallback, generic)
  assert.notDeepEqual(pair, fallback, q.id)
  for (const edit of [
    {id: 'custom'}, {prompt: 'Changed'}, {answer: 'Changed'}, {chapter: 'Changed'},
    {choices: null}, {choices: []}, {choices: [...q.choices].reverse()},
  ]) assert.deepEqual(firstStep({...q, ...edit}), fallback, q.id)
  assert.deepEqual(firstStep({...q, subject: 'Other'}), generic)
  for (const value of Object.values(pair)) {
    assert(!value.includes(q.answer), q.id)
    assert(!value.includes(q.prompt), q.id)
    assert.notEqual(value, q.choices[0], q.id)
  }
  hints.add(pair.hint)
  examples.add(pair.example)
}
assert(quick.length > 0)
assert.equal(hints.size, quick.length)
assert.equal(examples.size, quick.length)
console.log('Checked first steps for', quick.length, 'quick questions and edited-card fallbacks.')
