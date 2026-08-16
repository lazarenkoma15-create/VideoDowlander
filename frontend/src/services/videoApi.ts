import type { Video } from '../types/Video'

const MOCK_DELAY = 850

const mockVideo: Video = {
  title: 'Путешествие по северным горам — атмосферный фильм',
  thumbnail: '/mock-video-thumbnail.svg',
  duration: 763,
  formats: [
    { id: 'mp4-360', quality: '360p', extension: 'MP4' },
    { id: 'mp4-720', quality: '720p', extension: 'MP4' },
    { id: 'mp4-1080', quality: '1080p', extension: 'MP4' },
  ],
}

const isValidVideoUrl = (value: string) => {
  try {
    const url = new URL(value)
    return url.protocol === 'http:' || url.protocol === 'https:'
  } catch {
    return false
  }
}

export const getVideoInfo = async (url: string): Promise<Video> => {
  await new Promise((resolve) => window.setTimeout(resolve, MOCK_DELAY))

  if (!isValidVideoUrl(url)) {
    throw new Error('Invalid video URL')
  }

  return mockVideo
}
