// Google Analytics 4 and the cookie choice, shared by every page.
// Google is not contacted until the visitor accepts. Nothing is ever sent from
// local previews or from browsers signed in as an admin.
(() => {
    const MEASUREMENT_ID = 'G-XHE3NNPHP4';
    const CHOICE_KEY = 'analyticsConsent'; // 'granted' or 'denied'
    const isLocal = window.location.protocol === 'file:' || ['localhost', '127.0.0.1'].includes(window.location.hostname);
    const isAdmin = () => localStorage.getItem('authRole') === 'Admin' && !!localStorage.getItem('authToken');
    const isOff = () => isLocal || isAdmin() || localStorage.getItem(CHOICE_KEY) !== 'granted';

    // Google's opt-out flag. It is read before each hit, so a new choice or an admin sign-in takes effect immediately.
    Object.defineProperty(window, `ga-disable-${MEASUREMENT_ID}`, { get: isOff });

    window.dataLayer = window.dataLayer || [];
    window.gtag = function () { window.dataLayer.push(arguments); };

    window.trackEvent = (name, params = {}) => {
        if (!isOff()) window.gtag('event', name, params);
    };

    let started = false;
    const start = () => {
        if (started || isOff()) return;
        started = true;
        const script = document.createElement('script');
        script.async = true;
        script.src = `https://www.googletagmanager.com/gtag/js?id=${MEASUREMENT_ID}`;
        document.head.append(script);
        window.gtag('js', new Date());
        window.gtag('config', MEASUREMENT_ID);
    };

    const deleteAnalyticsCookies = () => {
        const names = document.cookie.split('; ').map((cookie) => cookie.split('=')[0]).filter((name) => name.startsWith('_ga'));
        const labels = window.location.hostname.split('.');
        const domains = ['', ...labels.map((_, index) => `; domain=${labels.slice(index).join('.')}`)];
        names.forEach((name) => domains.forEach((domain) => {
            document.cookie = `${name}=; max-age=0; path=/${domain}`;
        }));
    };

    const choose = (choice) => {
        localStorage.setItem(CHOICE_KEY, choice);
        document.getElementById('cookie-banner')?.remove();
        if (choice === 'granted') start();
        else deleteAnalyticsCookies();
    };

    const BANNER_CSS = `
        #cookie-banner { position: fixed; z-index: 10000; left: 1rem; right: 1rem; bottom: 1rem; max-width: 620px; margin: 0 auto; padding: 1.25rem 1.4rem; border-radius: 20px; background: #14202b; color: #fff; font: 400 1rem/1.5 'Figtree', 'Segoe UI', system-ui, sans-serif; box-shadow: 0 18px 40px -12px rgba(20, 32, 43, 0.6); }
        #cookie-banner p { margin: 0; color: inherit; font-size: 1rem; }
        #cookie-banner a { color: #83cdf7; text-decoration: underline; }
        #cookie-banner div { display: flex; flex-wrap: wrap; gap: 0.75rem; margin-top: 1rem; }
        #cookie-banner button { flex: 1 1 140px; padding: 0.75rem 1.25rem; border: 0; border-radius: 999px; background: #fff; color: #14202b; font: inherit; font-weight: 600; cursor: pointer; }
        #cookie-banner button:hover { background: #83cdf7; }
        #cookie-banner :focus-visible { outline: 3px solid #f97316; outline-offset: 3px; }
    `;

    const showBanner = () => {
        if (document.getElementById('cookie-banner')) return;
        const banner = document.createElement('section');
        banner.id = 'cookie-banner';
        banner.setAttribute('aria-label', 'Cookie choice');
        banner.innerHTML = `
            <style>${BANNER_CSS}</style>
            <p>May we use Google Analytics cookies to see how visitors use this site? The site works the same if you decline. <a href="privacy.html">Privacy notice</a></p>
            <div>
                <button type="button" data-choice="denied">Decline</button>
                <button type="button" data-choice="granted">Accept</button>
            </div>
        `;
        banner.addEventListener('click', (event) => {
            const choice = event.target.dataset.choice;
            if (choice) choose(choice);
        });
        document.body.prepend(banner);
    };

    const contactMethod = (href) => {
        if (href.startsWith('tel:')) return 'phone';
        if (href.startsWith('mailto:')) return 'email';
        if (href.startsWith('https://wa.me/')) return 'whatsapp';
        return null;
    };

    document.addEventListener('click', (event) => {
        // Any element with data-cookie-settings reopens the choice.
        if (event.target.closest?.('[data-cookie-settings]')) {
            showBanner();
            document.querySelector('#cookie-banner button').focus();
            return;
        }
        // Covers every contact link on the page: menu, contact cards and footer.
        const link = event.target.closest?.('a[href]');
        const method = link && contactMethod(link.href);
        if (method) window.trackEvent('contact_click', { method });
    }, true);

    start();
    if (!localStorage.getItem(CHOICE_KEY) && !isAdmin()) {
        if (document.body) showBanner();
        else document.addEventListener('DOMContentLoaded', showBanner);
    }
})();
