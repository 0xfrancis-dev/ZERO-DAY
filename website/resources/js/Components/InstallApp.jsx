import { useEffect, useState } from 'react';

/** Detects what this device can do so the page can offer the one thing that will actually work. */
export function useDevice() {
    const [d, setD] = useState({ os: 'other', standalone: false });
    useEffect(() => {
        const ua = navigator.userAgent || '';
        const os = /android/i.test(ua) ? 'android' : /iphone|ipad|ipod/i.test(ua) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1) ? 'ios' : /windows/i.test(ua) ? 'windows' : 'other';
        setD({ os, standalone: window.matchMedia('(display-mode: standalone)').matches || navigator.standalone === true });
    }, []);
    return d;
}

/**
 * Installs the web app (PWA). Where the browser offers a native install prompt (Chrome/Edge/Android) the button triggers it.
 * iPhone/iPad have no install prompt, so we show the real steps instead of a button that does nothing.
 */
export default function InstallApp({ os, standalone }) {
    const [evt, setEvt] = useState(null);
    const [done, setDone] = useState(false);
    useEffect(() => {
        const on = (e) => { e.preventDefault(); setEvt(e); };
        const installed = () => setDone(true);
        window.addEventListener('beforeinstallprompt', on);
        window.addEventListener('appinstalled', installed);
        return () => { window.removeEventListener('beforeinstallprompt', on); window.removeEventListener('appinstalled', installed); };
    }, []);
    if (standalone || done) return <p className="rounded-md border border-ok/40 px-3 py-2 text-sm text-ok" role="status">The web app is installed on this device.</p>;
    if (evt) {
        return <button type="button" onClick={async () => { evt.prompt(); await evt.userChoice; setEvt(null); }} className="rounded-md bg-cyan px-5 py-2.5 text-sm font-semibold text-ink shadow-lg shadow-cyan/20 hover:bg-cyan/90">Install web app</button>;
    }
    if (os === 'ios') {
        return (
            <ol className="list-decimal space-y-1 pl-5 text-sm text-muted">
                <li>Open this page in <strong className="text-text">Safari</strong>.</li>
                <li>Tap the <strong className="text-text">Share</strong> button.</li>
                <li>Choose <strong className="text-text">Add to Home Screen</strong>, then <strong className="text-text">Add</strong>.</li>
            </ol>
        );
    }
    return <p className="text-sm text-muted">Your browser has not offered installation yet. In Chrome or Edge open the menu and choose <strong className="text-text">Install app</strong> (or <strong className="text-text">Add to Home screen</strong> on Android).</p>;
}
