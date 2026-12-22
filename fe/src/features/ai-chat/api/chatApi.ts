import { api, apiError } from '../../../shared/api/client'
import type { components } from '../../../shared/api/generated/schema'

export type ChatMessage = Omit<components['schemas']['ChatMessage'], 'role'> & { role: 'user' | 'assistant' }

export async function sendChatMessage(messages: ChatMessage[]): Promise<ChatMessage> {
  const { data, error, response } = await api.POST('/api/chat/messages', { body: { messages } })
  if (!response.ok || !data) throw apiError(error)
  return { role: 'assistant', content: data.content }
}
