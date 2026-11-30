// The refusal check of the plugin (O1-1): a refused tool call gives a blocked trace. Run: node --test plugin/hooks/test/
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { refusalOf } from '../refusal.ts'

const result = (content: unknown, isError = true) => ({ role: 'user', content: [{ type: 'tool_result', tool_use_id: 't1', is_error: isError, content }] })

test('a "requires approval" result of a supervisor turn is a refusal', () => {
  assert.equal(refusalOf(result('This command requires approval')), 'This command requires approval')
})

test('an auto mode refusal in text parts is a refusal', () => {
  const text = refusalOf(result([{ type: 'text', text: 'Permission for this action was denied by the Claude Code auto mode classifier. Reason: [Destructive]' }]))
  assert.match(text ?? '', /auto mode classifier/)
})

test('a normal error and a good result are not refusals', () => {
  assert.equal(refusalOf(result('exit code 1: file not found')), undefined)
  assert.equal(refusalOf(result('This command requires approval', false)), undefined)
  assert.equal(refusalOf({ role: 'user', content: 'plain text' }), undefined)
})

test('the content array alone also works', () => {
  assert.equal(refusalOf(result("Claude requested permissions to write to C:\\x, but you haven't granted it yet.").content), "Claude requested permissions to write to C:\\x, but you haven't granted it yet.")
})
