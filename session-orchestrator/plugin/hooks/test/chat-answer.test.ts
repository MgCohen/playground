// Tests of the chat answer path with a fake engine. Run: node --test plugin/hooks/test/
// orch chat-answer (C#) closes the question only when exactly one is open, and acks it (no echo):
// StreamTests.A_chat_line_answers_only_when_one_decision_is_open_and_the_answer_has_an_ack.
import { test, beforeEach } from 'node:test'
import assert from 'node:assert/strict'
import { S } from '../state.ts'
import { answerFromChat, answerOwn, chatAnswer } from '../tools.ts'

type Fake = { $: any; orchCalls: string[][]; reply: { stdout: string } }

function fakeEngine(): Fake {
  const orchCalls: string[][] = []
  const reply = { stdout: 'Answered d1 from the chat.' }
  const files: Record<string, string> = {}
  const $ = {
    fs: { exists: async (p: string) => p in files, read: async (p: string) => files[p], write: async (p: string, t: unknown) => void (files[p] = String(t)) },
    clock: { now: async () => Date.parse('2026-11-17T12:00:00Z') },
    env: { get: async () => undefined },
    process: {
      run: async (argv: string[]) => {
        orchCalls.push(argv)
        return { exitCode: 0, stdout: reply.stdout }
      },
    },
  }
  return { $, orchCalls, reply }
}

function chat(text: string): any {
  return { door: 'prompt', origin: { kind: 'composer' }, message: { role: 'user', content: [{ type: 'text', text }] } }
}

let f: Fake

beforeEach(() => {
  Object.assign(S, { id: 's1', dir: 'store/sessions/s1', store: 'store', holder: 'live' })
  f = fakeEngine()
})

test('a plain chat message is left to the model: the hook does not close the question', async () => {
  await answerFromChat(f.$, chat('Why is the plugin sending my message back to this chat?'))
  assert.deepEqual(f.orchCalls, [])
})

test('a chat message with answer: goes to orch chat-answer without the prefix', async () => {
  await answerFromChat(f.$, chat('Answer: use the blue option'))
  assert.deepEqual(f.orchCalls, [['orch', 'chat-answer', 's1', '--text=use the blue option']])
})

test('a system-reminder block is not text of the user', async () => {
  await answerFromChat(f.$, chat('<system-reminder>\nThis conversation is now continuing in the app.\nanswer: no\n</system-reminder>\n\nCan you add those details?'))
  assert.deepEqual(f.orchCalls, [])
  await answerFromChat(f.$, chat('<system-reminder>\nApp guidance.\n</system-reminder>\nanswer: yes'))
  assert.deepEqual(f.orchCalls, [['orch', 'chat-answer', 's1', '--text=yes']])
})

test('a message that is not from the composer is not an answer', async () => {
  await answerFromChat(f.$, { door: 'prompt', origin: { kind: 'plugin' }, message: { role: 'user', content: [{ type: 'text', text: 'answer: yes' }] } })
  assert.deepEqual(f.orchCalls, [])
})

test('chatAnswer needs the prefix at the start and a text after it', () => {
  assert.equal(chatAnswer('answer: yes'), 'yes')
  assert.equal(chatAnswer('  ANSWER:  2: yes  '), '2: yes')
  assert.equal(chatAnswer('My answer: yes'), undefined)
  assert.equal(chatAnswer('answer:'), undefined)
  assert.equal(chatAnswer('Can you explain?'), undefined)
})

// orchestrator#4: the user writes "yes, looks good" with no prefix. The hook leaves it to the model,
// and the model closes the question with answer_own and the words of the user.
test('a plain chat reply closes the question through answer_own', async () => {
  await answerFromChat(f.$, chat('yes, looks good'))
  assert.deepEqual(f.orchCalls, [])
  const out = await answerOwn(f.$, { text: 'yes, looks good' })
  assert.deepEqual(f.orchCalls, [['orch', 'chat-answer', 's1', '--text=yes, looks good']])
  assert.match(out.result, /^Answered d1 from the chat\. The question is closed/)
})

test('answer_own gives the question id to orch chat-answer', async () => {
  f.reply.stdout = 'Answered d2 from the chat.'
  const out = await answerOwn(f.$, { text: 'use B', question: 'd2' })
  assert.deepEqual(f.orchCalls, [['orch', 'chat-answer', 's1', '--question', 'd2', '--text=use B']])
  assert.match(out.result, /Answered d2/)
})

test('answer_own says so when no question was closed', async () => {
  f.reply.stdout = '2 open questions: the chat line answers none of them. Give the question id.'
  const out = await answerOwn(f.$, { text: 'yes' })
  assert.match(out.result, /^orch: the answer was not recorded: 2 open questions/)
})

test('answer_own needs a text and an enabled session', async () => {
  assert.match((await answerOwn(f.$, { text: '  ' })).result, /give the words of the user/)
  Object.assign(S, { dir: undefined })
  assert.ok((await answerOwn(f.$, { text: 'yes' })).deny)
  assert.deepEqual(f.orchCalls, [])
})

test('answer_own does not ask for a retry when the question is already closed', async () => {
  f.reply.stdout = 'No open question: the chat line is not an answer.'
  const out = await answerOwn(f.$, { text: 'yes' })
  assert.match(out.result, /Do not call answer_own again/)
})
