import type { Video } from '../types/Video'

const API_BASE_URL = (
  import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5290'
).replace(/\/$/, '')

export type DownloadedVideo = {
  blob: Blob
  fileName: string
}

export const getVideoInfo = async (url: string): Promise<Video> => {
  const response = await sendRequest('/api/video/info', {
    url,
  })

  return response.json() as Promise<Video>
}

export const downloadVideo = async (
  url: string,
  formatId: string,
): Promise<DownloadedVideo> => {
  const response = await sendRequest('/api/video/download', {
    url,
    formatId,
  })

  return {
    blob: await response.blob(),
    fileName: getFileName(response.headers.get('Content-Disposition')),
  }
}

const sendRequest = async (path: string, body: object) => {
  let response: Response

  try {
    response = await fetch(`${API_BASE_URL}${path}`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(body),
    })
  } catch {
    throw new Error('Не удалось подключиться к backend.')
  }

  if (!response.ok) {
    throw new Error(await getErrorMessage(response))
  }

  return response
}

const getErrorMessage = async (response: Response) => {
  try {
    const problem = (await response.json()) as Record<string, unknown>

    if (typeof problem.detail === 'string') {
      return problem.detail
    }

    if (typeof problem.title === 'string') {
      return problem.title
    }
  } catch {
    // Ответ backend может не содержать JSON.
  }

  return 'Не удалось обработать запрос.'
}

const getFileName = (contentDisposition: string | null) => {
  const encodedName = contentDisposition?.match(/filename\*=UTF-8''([^;]+)/i)?.[1]

  if (encodedName) {
    return decodeURIComponent(encodedName)
  }

  return contentDisposition?.match(/filename="?([^";]+)"?/i)?.[1] ?? 'video.mp4'
}
