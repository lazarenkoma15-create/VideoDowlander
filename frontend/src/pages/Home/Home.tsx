import { useState } from 'react'
import UrlInput from '../../components/UrlInput/UrlInput'
import VideoCard from '../../components/VideoCard/VideoCard'
import { downloadVideo, getVideoInfo } from '../../services/videoApi'
import type { Video, VideoFormat } from '../../types/Video'
import './Home.css'

const getQualityValue = (format: VideoFormat) =>
  Number.parseInt(format.quality, 10) || 0

const getBestFormatId = (formats: VideoFormat[]) =>
  formats.reduce<VideoFormat | undefined>((best, format) => {
    if (!best || getQualityValue(format) > getQualityValue(best)) {
      return format
    }

    return best
  }, undefined)?.id ?? ''

function Home() {
  const [url, setUrl] = useState('')
  const [loadedVideoUrl, setLoadedVideoUrl] = useState('')
  const [video, setVideo] = useState<Video | null>(null)
  const [selectedFormatId, setSelectedFormatId] = useState('')
  const [isLoading, setIsLoading] = useState(false)
  const [isDownloading, setIsDownloading] = useState(false)
  const [error, setError] = useState('')
  const [downloadNotice, setDownloadNotice] = useState('')

  const handleUrlChange = (value: string) => {
    setUrl(value)
    setError('')
  }

  const handleSearch = async () => {
    const trimmedUrl = url.trim()

    if (!trimmedUrl) {
      setError('Пожалуйста, вставьте ссылку.')
      setVideo(null)
      setLoadedVideoUrl('')
      setSelectedFormatId('')
      setDownloadNotice('')
      return
    }

    setIsLoading(true)
    setError('')
    setVideo(null)
    setLoadedVideoUrl('')
    setSelectedFormatId('')
    setDownloadNotice('')

    try {
      const videoInfo = await getVideoInfo(trimmedUrl)
      setVideo(videoInfo)
      setLoadedVideoUrl(trimmedUrl)
      setSelectedFormatId(getBestFormatId(videoInfo.formats))
    } catch (requestError) {
      setError(
        requestError instanceof Error
          ? requestError.message
          : 'Не удалось получить информацию о видео.',
      )
    } finally {
      setIsLoading(false)
    }
  }

  const handleDownload = async () => {
    const selectedFormat = video?.formats.find(
      (format) => format.id === selectedFormatId,
    )

    if (!selectedFormat || !loadedVideoUrl) {
      return
    }

    setIsDownloading(true)
    setDownloadNotice('Подготавливаем видео...')

    try {
      const result = await downloadVideo(loadedVideoUrl, selectedFormat.id)
      const objectUrl = URL.createObjectURL(result.blob)
      const link = document.createElement('a')
      link.href = objectUrl
      link.download = result.fileName
      document.body.append(link)
      link.click()
      link.remove()
      window.setTimeout(() => URL.revokeObjectURL(objectUrl), 1000)
      setDownloadNotice('Скачивание началось')
    } catch (downloadError) {
      setDownloadNotice(
        downloadError instanceof Error
          ? downloadError.message
          : 'Не удалось скачать видео.',
      )
    } finally {
      setIsDownloading(false)
    }
  }

  return (
    <main className="home">
      <div className="home__container">
        <header className="home__header">
          <a className="home__brand" href="/" aria-label="VideoDownloader">
            <span className="home__brand-icon" aria-hidden="true">
              <svg viewBox="0 0 24 24">
                <path d="M12 4v11m0 0 4.5-4.5M12 15l-4.5-4.5M5 20h14" />
              </svg>
            </span>
            Video<span>Downloader</span>
          </a>
        </header>

        <section className="home__intro">
          <span className="home__badge">Быстро · Просто · Удобно</span>
          <h1>Скачивайте видео<br />в нужном качестве</h1>
          <p>Вставьте ссылку, выберите формат и подготовьте видео к скачиванию.</p>
        </section>

        <section className="home__workspace" aria-label="Поиск видео">
          <UrlInput
            value={url}
            isLoading={isLoading}
            onChange={handleUrlChange}
            onSubmit={handleSearch}
          />

          {error && (
            <p className="home__error" role="alert">
              <span aria-hidden="true">!</span>
              {error}
            </p>
          )}

          {isLoading && (
            <div className="home__loading" role="status" aria-live="polite">
              <span className="home__spinner" aria-hidden="true" />
              Получаем информацию о видео...
            </div>
          )}

          {video && !isLoading && (
            <VideoCard
              video={video}
              selectedFormatId={selectedFormatId}
              downloadNotice={downloadNotice}
              isDownloading={isDownloading}
              onFormatChange={(formatId) => {
                setSelectedFormatId(formatId)
                setDownloadNotice('')
              }}
              onDownload={handleDownload}
            />
          )}
        </section>

        <p className="home__footer">Сейчас поддерживаются ссылки YouTube</p>
      </div>
    </main>
  )
}

export default Home
