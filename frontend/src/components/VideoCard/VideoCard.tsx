import QualitySelect from '../QualitySelect/QualitySelect'
import type { Video } from '../../types/Video'
import './VideoCard.css'

type VideoCardProps = {
  video: Video
  selectedFormatId: string
  downloadNotice: string
  isDownloading: boolean
  onFormatChange: (formatId: string) => void
  onDownload: () => void
}

const formatDuration = (duration: number) => {
  const hours = Math.floor(duration / 3600)
  const minutes = Math.floor((duration % 3600) / 60)
  const seconds = duration % 60

  if (hours > 0) {
    return `${hours}:${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`
  }

  return `${minutes}:${String(seconds).padStart(2, '0')}`
}

function VideoCard({
  video,
  selectedFormatId,
  downloadNotice,
  isDownloading,
  onFormatChange,
  onDownload,
}: VideoCardProps) {
  return (
    <article className="video-card">
      <div className="video-card__preview">
        <img
          className="video-card__thumbnail"
          src={video.thumbnail}
          alt={`Превью видео «${video.title}»`}
        />
        <span className="video-card__duration">
          {formatDuration(video.duration)}
        </span>
      </div>

      <div className="video-card__content">
        <div className="video-card__heading">
          <span className="video-card__eyebrow">Видео найдено</span>
          <h2 className="video-card__title">{video.title}</h2>
        </div>

        <QualitySelect
          formats={video.formats}
          selectedFormatId={selectedFormatId}
          onChange={onFormatChange}
        />

        <button
          className="video-card__download"
          type="button"
          onClick={onDownload}
          disabled={!selectedFormatId || isDownloading}
        >
          <svg viewBox="0 0 24 24" aria-hidden="true">
            <path d="M12 3v12m0 0 5-5m-5 5-5-5M5 21h14" />
          </svg>
          {isDownloading ? 'Подготовка...' : 'Скачать видео'}
        </button>

        <p className="video-card__notice" aria-live="polite">
          {downloadNotice}
        </p>
      </div>
    </article>
  )
}

export default VideoCard
