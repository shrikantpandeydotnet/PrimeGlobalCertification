(() => {
  'use strict';

  const form = document.querySelector('#client-search-form');
  const certificateInput = document.querySelector('#certificate-number');
  const searchButton = document.querySelector('#search-button');
  const message = document.querySelector('#search-message');
  const results = document.querySelector('#search-results');
  const details = document.querySelector('#certificate-details');

  if (!form || !certificateInput || !searchButton || !message || !results || !details) {
    return;
  }

  const fields = [
    ['Certificate No', 'certificateNumber'],
    ['Company Name', 'companyName'],
    ['Address', 'address'],
    ['Country', 'country'],
    ['Scope', 'scope'],
    ['Standard', 'standard'],
    ['Issue Date', 'issueDate'],
    ['Expire Date', 'expireDate'],
    ['Status', 'status']
  ];

  function clearResults() {
    details.replaceChildren();
    results.hidden = true;
    message.textContent = '';
    message.className = 'client-search-message';
  }

  function showMessage(text, type = '') {
    message.textContent = text;
    message.className = `client-search-message${type ? ` is-${type}` : ''}`;
  }

  function displayCertificate(certificate) {
    const rows = fields.map(([label, key]) => {
      const row = document.createElement('tr');
      const heading = document.createElement('th');
      const value = document.createElement('td');
      heading.scope = 'row';
      heading.textContent = label;
      value.textContent = certificate[key] ?? '—';
      row.append(heading, value);
      return row;
    });

    details.replaceChildren(...rows);
    results.hidden = false;
  }

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    clearResults();

    const certificateNumber = certificateInput.value.trim();
    if (!certificateNumber) {
      showMessage('Enter a certificate number to search.', 'error');
      certificateInput.focus();
      return;
    }

    searchButton.disabled = true;
    showMessage('Searching…');

    try {
      const url = new URL('/api/client-search', window.location.origin);
      url.searchParams.set('certificateNumber', certificateNumber);
      const response = await fetch(url, {
        headers: { Accept: 'application/json' }
      });
      const payload = await response.json().catch(() => ({}));

      if (response.status === 404) {
        showMessage('No certificate was found for that number.', 'error');
        return;
      }

      if (!response.ok) {
        throw new Error(payload.error || 'The search could not be completed. Please try again later.');
      }

      displayCertificate(payload.certificate);
      showMessage('Certificate found.', 'success');
    } catch (error) {
      showMessage(error.message || 'Unable to reach the search service. Please try again later.', 'error');
    } finally {
      searchButton.disabled = false;
    }
  });

  form.addEventListener('reset', () => {
    window.setTimeout(() => {
      clearResults();
      certificateInput.focus();
    }, 0);
  });
})();
