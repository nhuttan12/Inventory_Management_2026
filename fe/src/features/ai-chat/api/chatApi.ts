export type ChatMessage = { role: 'user' | 'assistant'; content: string }

export async function sendChatMessage(messages: ChatMessage[]): Promise<ChatMessage> {
  const response = await fetch('/api/chat/messages', {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ messages }),
  })
  if (!response.ok) {
    const error: { title?: string; message?: string } = await response.json().catch(() => ({}))
    throw new Error(error.title || error.message || 'Không thể gửi tin nhắn. Vui lòng thử lại.')
  }
  const result: { content: string } = await response.json()
  return { role: 'assistant', content: result.content }
}
