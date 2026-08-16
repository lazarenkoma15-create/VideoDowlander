export type VideoFormat = {
  id: string
  quality: string
  extension: string
}

export type Video = {
  title: string
  thumbnail: string
  duration: number
  formats: VideoFormat[]
}
