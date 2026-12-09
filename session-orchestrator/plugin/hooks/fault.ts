// The delivery fault (FX2): a failed delivery is never silent. The beat retries a failed delivery, because the
// wanted flag stays set. After FAULT_AFTER failures in a row, the session shows one fault: a blocked envelope to the
// user and a prompt in the chat. A later success clears it and tells the session.

export const FAULT_AFTER = 2

export type FaultState = { failures: number; shown: boolean; last: string }

export function newFault(): FaultState {
  return { failures: 0, shown: false, last: '' }
}

// A failure: true when the session must show the fault now (once for each episode).
export function noteFailure(fault: FaultState, error: string): boolean {
  fault.failures += 1
  fault.last = error.slice(0, 300)
  if (fault.shown || fault.failures < FAULT_AFTER) return false
  fault.shown = true
  return true
}

// A success: true when a fault was shown, so the session must say that the delivery works again.
export function noteSuccess(fault: FaultState): boolean {
  const recovered = fault.shown
  fault.failures = 0
  fault.shown = false
  fault.last = ''
  return recovered
}

export function faultPrompt(fault: FaultState, sessionId: string): string {
  return [
    `[orch fault] The delivery of your orchestrator inbox failed ${fault.failures} times in a row. The messages wait in the store; the plugin retries at each beat.`,
    `Last error: ${fault.last}`,
    `Read the waiting messages now with: orch watch --to session:${sessionId} --list`,
    'Then tell your parent with mcp__orch__send that the delivery fails, with the error. Do not wait silently.',
  ].join('\n')
}

export const RECOVERED_TEXT = '[orch fault cleared] The delivery of your orchestrator inbox works again.'
