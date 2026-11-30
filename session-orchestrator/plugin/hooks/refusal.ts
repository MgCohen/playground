// O1-1: a refused tool call must not leave a silent child. The plugin sees each tool result, and posts a blocked
// trace to the user when the engine refused the call, so the orch UI shows it while the child asks or waits.
import { S } from './state.ts'
import { log } from './backend.ts'
import { post } from './stream.ts'

const REFUSAL = /requires approval|denied by the Claude Code auto mode classifier|you haven't granted it yet|doesn't want to proceed with this tool use/i
const TEXT_CHARS = 300

function textOf(content: unknown): string {
  if (typeof content === 'string') return content
  if (!Array.isArray(content)) return ''
  return content.map(part => (typeof part === 'string' ? part : typeof part?.text === 'string' ? part.text : '')).join(' ')
}

// The refusal text of a tool result, or undefined when the result is not a refusal of the engine.
export function refusalOf(message: any): string | undefined {
  const parts = Array.isArray(message) ? message : Array.isArray(message?.content) ? message.content : []
  for (const part of parts) {
    if (part?.type !== 'tool_result' || part.is_error !== true) continue
    const text = textOf(part.content)
    if (REFUSAL.test(text)) return text.replace(/\s+/g, ' ').trim().slice(0, TEXT_CHARS)
  }
  return undefined
}

export async function reportRefusal($: any, message: any): Promise<void> {
  const text = refusalOf(message)
  if (!text || !S.id) return
  await post($, 'blocked', `session:${S.id}`, 'user', { text: `tool call refused: ${text}`, reason: 'tool-refused' })
  await log($, `tool call refused: ${text.slice(0, 120)}`)
}
