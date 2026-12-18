import { useMutation } from '@tanstack/react-query'
import { sendChatMessage } from '../api/chatApi'

export function useSendChatMessage() {
  return useMutation({ mutationFn: sendChatMessage, retry: false })
}
