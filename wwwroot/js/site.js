// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

document.querySelectorAll('form[data-ajax-cart]').forEach(form => {
    form.addEventListener('submit', async event => {
        event.preventDefault();

        const button = form.querySelector('button[type="submit"]');
        if (!button) return;

        const originalText = button.textContent;
        button.disabled = true;
        button.textContent = 'Adding...';

        try {
            const response = await fetch(form.action, {
                method: 'POST',
                body: new FormData(form),
                credentials: 'same-origin',
                headers: {
                    'X-Requested-With': 'XMLHttpRequest'
                }
            });

            if (response.redirected) {
                window.location.assign(response.url);
                return;
            }

            const result = await response.json();
            if (!response.ok) {
                throw new Error(result.message || 'The instrument could not be added to your cart.');
            }

            button.textContent = 'Added to cart';
            button.classList.add('is-added');
            button.setAttribute('aria-label', 'Added to cart');
        } catch (error) {
            console.error(error);
            button.disabled = false;
            button.textContent = originalText;
            button.setAttribute('title', error instanceof Error ? error.message : 'Unable to add this instrument.');
        }
    });
});
