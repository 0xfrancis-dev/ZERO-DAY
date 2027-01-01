import { useEffect, useRef, useState } from 'react';

/**
 * A SCRIPTED preview of the game's simulated terminal (labelled as such). It does not run anything: it types out a
 * fixed, fictional investigation using commands the real engine supports (ls, cat, grep, wc, sort, uniq).
 */
const SCRIPT = [
    { cmd: 'cd /var/log/auth', out: [] },
    { cmd: 'ls -l', out: ['-rw-r--r--  analyst  auth.log', '-rw-r--r--  analyst  auth.log.1'] },
    { cmd: 'grep -c "Failed password" auth.log', out: ['214'] },
    { cmd: 'grep "Failed password" auth.log | cut -d" " -f9 | sort | uniq -c', out: ['    3 dcarter', '  211 root'] },
    { cmd: 'grep "Accepted" auth.log | tail -n 1', out: ['Mar 02 02:14:09 srv-fin sshd: Accepted password for root from 203.0.113.77'] },
    { cmd: 'hint', out: ['Root logged in from an address that never appears in the staff list. Note it as evidence.'] },
];

export default function TerminalDemo({ className = '' }) {
    const [lines, setLines] = useState([]);
    const [typing, setTyping] = useState('');
    const box = useRef(null);
    useEffect(() => {
        const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
        if (reduce) {
            setLines(SCRIPT.flatMap((s) => [{ t: 'cmd', v: s.cmd }, ...s.out.map((o) => ({ t: 'out', v: o }))]));
            return undefined;
        }
        let dead = false;
        const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
        (async () => {
            while (!dead) {
                setLines([]);
                for (const step of SCRIPT) {
                    for (let i = 1; i <= step.cmd.length && !dead; i++) { setTyping(step.cmd.slice(0, i)); await sleep(28 + Math.random() * 40); }
                    if (dead) return;
                    await sleep(250);
                    setTyping('');
                    setLines((l) => [...l, { t: 'cmd', v: step.cmd }, ...step.out.map((o) => ({ t: 'out', v: o }))]);
                    await sleep(900);
                }
                await sleep(3500);
            }
        })();
        return () => { dead = true; };
    }, []);
    useEffect(() => { if (box.current) box.current.scrollTop = box.current.scrollHeight; }, [lines, typing]);
    return (
        <figure className={`overflow-hidden rounded-xl border border-line bg-[#04080f] shadow-2xl shadow-cyan/10 ${className}`} aria-label="Scripted preview of the simulated terminal">
            <div className="flex items-center gap-2 border-b border-line bg-panel px-4 py-2">
                <span className="h-2.5 w-2.5 rounded-full bg-bad/80" /><span className="h-2.5 w-2.5 rounded-full bg-warn/80" /><span className="h-2.5 w-2.5 rounded-full bg-ok/80" />
                <span className="ml-3 font-mono text-xs text-muted">analyst@nexus-soc: simulated terminal</span>
            </div>
            <div ref={box} className="h-64 overflow-hidden px-4 py-3 font-mono text-[13px] leading-relaxed" role="img" aria-label="A fictional investigation typed out line by line">
                {lines.map((l, i) => l.t === 'cmd'
                    ? <p key={i}><span className="text-cyan">$</span> <span className="text-text">{l.v}</span></p>
                    : <p key={i} className="text-muted">{l.v}</p>)}
                <p><span className="text-cyan">$</span> <span className="caret text-text">{typing}</span></p>
            </div>
            <figcaption className="border-t border-line px-4 py-2 text-xs text-muted">Scripted preview. Fictional data only; the real terminal runs inside the game and never touches your computer.</figcaption>
        </figure>
    );
}
