import type { VideoFormat } from '../../types/Video'
import './QualitySelect.css'

type QualitySelectProps = {
  formats: VideoFormat[]
  selectedFormatId: string
  onChange: (formatId: string) => void
}

function QualitySelect({
  formats,
  selectedFormatId,
  onChange,
}: QualitySelectProps) {
  return (
    <div className="quality-select">
      <label className="quality-select__label" htmlFor="video-quality">
        Качество
      </label>
      <div className="quality-select__control">
        <select
          id="video-quality"
          className="quality-select__field"
          value={selectedFormatId}
          onChange={(event) => onChange(event.target.value)}
        >
          {formats.map((format) => (
            <option key={format.id} value={format.id}>
              {format.quality} {format.extension.toUpperCase()}
            </option>
          ))}
        </select>
      </div>
    </div>
  )
}

export default QualitySelect
