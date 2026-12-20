document.querySelectorAll('[data-password-tools]').forEach(form => {
    const input = form.querySelector('[data-pw-input]');
    const showButton = form.querySelector('[data-pw-show]');
    const generateButton = form.querySelector('[data-pw-generate]');
    const meter = form.querySelector('[data-pw-meter]');

    function showPassword(show) {
        input.type = show ? 'text' : 'password';
        showButton.textContent = show ? 'Ukryj' : 'Pokaż';
    }

    function updateMeter() {
        const v = input.value;
        const score = [v.length >= 8, v.length >= 12, /[a-z]/.test(v) && /[A-Z]/.test(v), /\d/.test(v), /[^A-Za-z0-9]/.test(v)]
            .filter(Boolean).length;
        meter.style.width = v ? `${Math.max(1, score) * 20}%` : '0';
        meter.style.background = score <= 2 ? 'var(--err)' : score === 3 ? 'var(--peach)' : '#7FA37A';
    }

    function generatePassword() {
        const chars = 'abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789!?#%';
        const pick = () => chars[crypto.getRandomValues(new Uint32Array(1))[0] % chars.length];
        let value;
        do {
            value = Array.from({length: 12}, pick).join('');
        } while (!/\d/.test(value) || !/[a-z]/.test(value) || !/[A-Z]/.test(value));
        return value;
    }

    showButton.addEventListener('click', () => showPassword(input.type === 'password'));
    input.addEventListener('input', updateMeter);
    generateButton.addEventListener('click', () => {
        input.value = generatePassword();
        showPassword(true);
        input.dispatchEvent(new Event('input'));
    });
});
