const antiForgery = document.querySelector('#savedAntiForgery input[name="__RequestVerificationToken"]')?.value || '';

document.querySelectorAll('.saved-card-actions form').forEach(form => {
    form.addEventListener('submit', async event => {
        event.preventDefault();
        const data = new FormData(form);
        try {
            const response = await fetch(form.action, {
                method: 'POST',
                credentials: 'same-origin',
                headers: { RequestVerificationToken: data.get('__RequestVerificationToken') || antiForgery },
                body: data
            });
            if (!response.ok) throw new Error('Nie udało się zmienić statusu miejsca.');
            location.reload();
        } catch (error) { alert(error.message); }
    });
});

document.querySelectorAll('[data-action="remove"]').forEach(button => {
    button.addEventListener('click', async () => {
        if (!confirm('Usunąć to miejsce z zapisanych?')) return;
        try {
            const response = await fetch(`/api/saved/${button.dataset.placeId}`, {
                method: 'DELETE',
                credentials: 'same-origin',
                headers: { RequestVerificationToken: antiForgery }
            });
            if (!response.ok) throw new Error('Nie udało się usunąć zapisanego miejsca.');
            location.reload();
        } catch (error) { alert(error.message); }
    });
});
