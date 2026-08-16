import type { FormEvent } from 'react'
import './UrlInput.css'

type UrlInputProps = {
  value: string
  isLoading: boolean
  onChange: (value: string) => void
  onSubmit: () => void
}

function UrlInput({ value, isLoading, onChange, onSubmit }: UrlInputProps) {
  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    if (!isLoading) {
      onSubmit()
    }
  }

  return (
    <form className="url-input" onSubmit={handleSubmit} noValidate>
      <label className="url-input__label" htmlFor="video-url">
        Ссылка на видео
      </label>
      <div className="url-input__controls">
        <input
          id="video-url"
          className="url-input__field"
          type="url"
          value={value}
          onChange={(event) => onChange(event.target.value)}
          placeholder="Вставьте ссылку на видео"
          autoComplete="url"
          aria-label="Ссылка на видео"
        />
        <button
          className="url-input__button"
          type="submit"
          disabled={isLoading}
        >
          {isLoading ? 'Загрузка...' : 'Найти видео'}
        </button>
      </div>
    </form>
  )
}

export default UrlInput
