// The "Forgot password" card: email, then the 6-digit code, then the new password.
(() => {
    const cfg = window.ForgotPage;
    if (!cfg) return;

    const { post } = App;
    const modalEl = document.getElementById('forgotModal');
    const modal = new bootstrap.Modal(modalEl);
    const boxes = [...document.querySelectorAll('.code-box')];
    const STEPS = ['fpStep1', 'fpStep2', 'fpStep3', 'fpStep4'];

    let email = '';
    let token = '';
    let timer = null;
    let verifying = false;

    const show = n => STEPS.forEach((id, i) =>
        document.getElementById(id).classList.toggle('d-none', i !== n - 1));

    const showError = (id, text) => $('#' + id).text(text || '').toggleClass('d-none', !text);

    // A button with a spinner while the server works
    function busy(button, on, label) {
        button.disabled = on;
        button.innerHTML = on ? `<span class="spinner-border spinner-border-sm me-2"></span>${label}` : label;
    }

    function startCooldown() {
        clearInterval(timer);
        const resend = document.getElementById('fpResend');
        let seconds = 60;

        const tick = () => {
            resend.disabled = seconds > 0;
            resend.textContent = seconds > 0 ? `Resend code (${seconds}s)` : 'Resend code';
            if (--seconds < 0) clearInterval(timer);
        };
        tick();
        timer = setInterval(tick, 1000);
    }

    $('#forgotLink').on('click', e => { e.preventDefault(); modal.show(); });

    // Step 1: send the code (the button spins until the email is really sent)
    $('#fpSend').on('click', async function () {
        email = $('#fpEmail').val().trim();
        if (!email) return showError('fpError1', 'Enter your email.');

        showError('fpError1', '');
        busy(this, true, 'Sending...');
        const result = await post(cfg.urls.send, { email });
        busy(this, false, 'Send code');

        if (!result.success) return showError('fpError1', result.message);

        $('#fpEmailShown').text(email);      // .text(): never read as HTML
        show(2);
        startCooldown();
        boxes[0].focus();
    });

    // Resend
    $('#fpResend').on('click', async function () {
        busy(this, true, 'Sending...');
        await post(cfg.urls.send, { email });
        boxes.forEach(b => b.value = '');
        showError('fpError2', '');
        startCooldown();
        boxes[0].focus();
    });

    // Step 2: the six boxes
    async function tryVerify() {
        const code = boxes.map(b => b.value).join('');
        if (code.length !== 6 || verifying) return;

        verifying = true;
        showError('fpError2', '');
        boxes.forEach(b => b.disabled = true);

        const result = await post(cfg.urls.verify, { email, code });

        verifying = false;
        boxes.forEach(b => b.disabled = false);

        if (!result.success) {
            showError('fpError2', result.message);
            boxes.forEach(b => b.value = '');
            boxes[0].focus();
            return;
        }

        token = result.token;
        show(3);
        $('#fpNew').focus();
    }

    boxes.forEach((box, i) => {
        box.addEventListener('input', () => {
            box.value = box.value.replace(/\D/g, '').slice(-1);
            if (box.value && i < 5) boxes[i + 1].focus();
            tryVerify();
        });

        box.addEventListener('keydown', e => {
            if (e.key === 'Backspace' && !box.value && i > 0) boxes[i - 1].focus();
        });

        // Pasting "123456" fills all the boxes
        box.addEventListener('paste', e => {
            e.preventDefault();
            const digits = (e.clipboardData.getData('text') || '').replace(/\D/g, '').slice(0, 6);
            digits.split('').forEach((d, k) => boxes[k].value = d);
            boxes[Math.min(digits.length, 5)].focus();
            tryVerify();
        });
    });

    // Step 3: the new password
    $('#fpSave').on('click', async function () {
        const password = $('#fpNew').val();
        if (password !== $('#fpConfirm').val())
            return showError('fpError3', 'The two passwords are not the same.');

        showError('fpError3', '');
        busy(this, true, 'Saving...');
        const result = await post(cfg.urls.reset, { email, token, newPassword: password });
        busy(this, false, 'Change password');

        if (!result.success) return showError('fpError3', result.message);

        token = '';
        show(4);
    });

    // Every time the card closes, it starts again from step 1
    modalEl.addEventListener('hidden.bs.modal', () => {
        clearInterval(timer);
        token = '';
        $('#fpEmail, #fpNew, #fpConfirm').val('');
        boxes.forEach(b => b.value = '');
        [1, 2, 3].forEach(n => showError('fpError' + n, ''));
        show(1);
    });
})();