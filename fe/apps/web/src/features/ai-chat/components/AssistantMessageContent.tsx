import Markdown from 'react-markdown'
import { LibText } from '../../../shared/components/LibText/LibText'

export function AssistantMessageContent({ content }: { content: string }) {
  return <div className="min-w-0 flex-1 rounded-xl rounded-tl-sm bg-[#f8f8fd] px-3 py-2.5 text-[13px] leading-6 text-[#555765] sm:px-4">
    <Markdown skipHtml disallowedElements={['img']} components={{
      p: ({ children }) => <LibText as="p" className="my-2 whitespace-pre-wrap break-words first:mt-0 last:mb-0">{children}</LibText>,
      strong: ({ children }) => <LibText as="strong" className="font-semibold text-[#343544]">{children}</LibText>,
      h1: ({ children }) => <LibText as="h3" className="mb-2 mt-3 text-sm font-semibold text-[#343544] first:mt-0">{children}</LibText>,
      h2: ({ children }) => <LibText as="h3" className="mb-2 mt-3 text-sm font-semibold text-[#343544] first:mt-0">{children}</LibText>,
      h3: ({ children }) => <LibText as="h4" className="mb-2 mt-3 text-sm font-semibold text-[#343544] first:mt-0">{children}</LibText>,
      ul: ({ children }) => <ul className="my-2 list-disc space-y-1 pl-5 last:mb-0">{children}</ul>,
      ol: ({ children }) => <ol className="my-2 list-decimal space-y-1 pl-5 last:mb-0">{children}</ol>,
      li: ({ children }) => <li className="break-words pl-1">{children}</li>,
      a: ({ href, children }) => <a href={href} target="_blank" rel="noopener noreferrer" className="break-all text-[#625ccb] underline underline-offset-2">{children}</a>,
      code: ({ children }) => <code className="break-words rounded bg-[#eeedf8] px-1 py-0.5 text-xs">{children}</code>,
      pre: ({ children }) => <pre className="my-2 overflow-x-auto rounded-lg bg-[#eeedf8] p-3 text-xs">{children}</pre>,
    }}>{content}</Markdown>
  </div>
}
