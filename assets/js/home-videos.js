(() => {
  const modal = document.querySelector('#homeVideoModal');
  const options = document.querySelector('#home-video-options');
  const prompt = document.querySelector('#home-video-prompt');
  const status = document.querySelector('#home-video-status');
  const player = document.querySelector('#home-video-player');
  const frame = document.querySelector('#home-video-frame');
  const title = document.querySelector('#home-video-modal-title');
  const backButton = document.querySelector('#home-video-back');

  if (!modal || !options || !prompt || !status || !player || !frame || !title || !backButton) {
    return;
  }

  const defaultTitle = title.textContent;
  let selectedOption;

  function getYouTubeVideoId(value) {
    let url;
    try {
      url = new URL(value);
    } catch {
      return null;
    }

    if (url.protocol !== 'https:') {
      return null;
    }

    const host = url.hostname.toLowerCase();
    let videoId = null;

    if (host === 'youtu.be') {
      videoId = url.pathname.split('/').filter(Boolean)[0];
    } else if (['youtube.com', 'www.youtube.com', 'm.youtube.com', 'youtube-nocookie.com', 'www.youtube-nocookie.com'].includes(host)) {
      if (url.pathname === '/watch') {
        videoId = url.searchParams.get('v');
      } else {
        videoId = url.pathname.match(/^\/(?:embed|shorts|live)\/([^/]+)/)?.[1] ?? null;
      }
    }

    return videoId && /^[A-Za-z0-9_-]{11}$/.test(videoId) ? videoId : null;
  }

  function resetModal() {
    frame.removeAttribute('src');
    player.hidden = true;
    options.hidden = false;
    prompt.hidden = false;
    status.textContent = '';
    title.textContent = defaultTitle;
    selectedOption = null;
  }

  options.querySelectorAll('[data-video-url]').forEach((option) => {
    option.addEventListener('click', () => {
      const videoId = getYouTubeVideoId(option.dataset.videoUrl || '');
      if (!videoId) {
        status.textContent = `The ${option.dataset.videoLanguage} video link is not set yet. Add its YouTube URL in index.html to enable playback.`;
        return;
      }

      selectedOption = option;
      status.textContent = '';
      prompt.hidden = true;
      options.hidden = true;
      player.hidden = false;
      title.textContent = `${option.dataset.videoLanguage} video`;
      frame.src = `https://www.youtube-nocookie.com/embed/${encodeURIComponent(videoId)}?autoplay=1&rel=0`;
      backButton.focus();
    });
  });

  backButton.addEventListener('click', () => {
    frame.removeAttribute('src');
    player.hidden = true;
    options.hidden = false;
    prompt.hidden = false;
    title.textContent = defaultTitle;
    if (selectedOption) {
      selectedOption.focus();
    }
  });

  modal.addEventListener('hidden.bs.modal', resetModal);
})();
