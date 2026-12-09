// Tests of the delivery fault (FX2): a failed delivery is retried, and after two failures the session shows one fault.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { FAULT_AFTER, faultPrompt, newFault, noteFailure, noteSuccess } from '../fault.ts'

test('the first failure only retries; the second shows the fault once', () => {
  const fault = newFault()
  assert.equal(FAULT_AFTER, 2)
  assert.equal(noteFailure(fault, 'still running after 60000ms'), false)
  assert.equal(noteFailure(fault, 'still running after 60000ms'), true)
  assert.equal(noteFailure(fault, 'still running after 60000ms'), false, 'one fault for each episode')
  assert.equal(fault.failures, 3)
})

test('a success after a shown fault clears it and says so; a new episode shows again', () => {
  const fault = newFault()
  noteFailure(fault, 'a')
  noteFailure(fault, 'b')
  assert.equal(noteSuccess(fault), true)
  assert.equal(noteSuccess(fault), false)
  assert.equal(noteFailure(fault, 'c'), false)
  assert.equal(noteFailure(fault, 'd'), true)
})

test('the prompt names the count, the error and the command that reads the waiting messages', () => {
  const fault = newFault()
  noteFailure(fault, 'x'.repeat(500))
  noteFailure(fault, 'orch: $.process.run(orch) aborted: still running after 60000ms')
  const text = faultPrompt(fault, 'abc')
  assert.match(text, /failed 2 times/)
  assert.match(text, /still running after 60000ms/)
  assert.match(text, /orch watch --to session:abc --list/)
  assert.match(text, /mcp__orch__send/)
})
