import { useEffect, useRef } from 'react';

/**
 * Decorative "network under watch" canvas: drifting nodes joined by faint links, with one red node (GHOST) that
 * the links quietly avoid. Pure decoration (aria-hidden). Cheap on purpose: ~50 nodes, 30 fps cap, pauses when off
 * screen or the tab is hidden, and draws a single still frame for people who prefer reduced motion.
 */
export default function HeroNetwork({ className = '' }) {
    const ref = useRef(null);
    useEffect(() => {
        const canvas = ref.current;
        if (!canvas) return undefined;
        const ctx = canvas.getContext('2d');
        if (!ctx) return undefined;
        const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
        let w = 0; let h = 0; let nodes = []; let raf = 0; let last = 0; let visible = true;
        const dpr = Math.min(window.devicePixelRatio || 1, 2);

        const seed = () => {
            const count = w < 640 ? 28 : 52;
            nodes = Array.from({ length: count }, () => ({ x: Math.random() * w, y: Math.random() * h, vx: (Math.random() - 0.5) * 0.25, vy: (Math.random() - 0.5) * 0.25, r: 1 + Math.random() * 1.6 }));
            nodes[0].ghost = true; nodes[0].r = 3.2; nodes[0].x = w * 0.78; nodes[0].y = h * 0.42;
        };
        const resize = () => {
            const rect = canvas.getBoundingClientRect();
            w = rect.width; h = rect.height;
            canvas.width = w * dpr; canvas.height = h * dpr;
            ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
            seed();
        };
        const frame = (t) => {
            raf = requestAnimationFrame(frame);
            if (!visible || t - last < 33) return;
            last = t;
            draw(t);
        };
        const draw = (t) => {
            ctx.clearRect(0, 0, w, h);
            const link = w < 640 ? 100 : 140;
            for (const n of nodes) {
                if (!reduce) { n.x += n.vx; n.y += n.vy; if (n.x < 0 || n.x > w) n.vx *= -1; if (n.y < 0 || n.y > h) n.vy *= -1; }
            }
            for (let i = 0; i < nodes.length; i++) {
                for (let j = i + 1; j < nodes.length; j++) {
                    const a = nodes[i]; const b = nodes[j];
                    const d = Math.hypot(a.x - b.x, a.y - b.y);
                    if (d < link && !a.ghost && !b.ghost) {
                        ctx.strokeStyle = `rgba(34,211,238,${(1 - d / link) * 0.28})`;
                        ctx.lineWidth = 1; ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(b.x, b.y); ctx.stroke();
                    }
                }
            }
            for (const n of nodes) {
                if (n.ghost) {
                    const pulse = 0.5 + 0.5 * Math.sin(t / 500);
                    ctx.fillStyle = `rgba(248,113,113,${0.12 + 0.12 * pulse})`; ctx.beginPath(); ctx.arc(n.x, n.y, 16 + 8 * pulse, 0, 7); ctx.fill();
                    ctx.fillStyle = '#f87171'; ctx.beginPath(); ctx.arc(n.x, n.y, n.r, 0, 7); ctx.fill();
                } else {
                    ctx.fillStyle = 'rgba(125,211,252,.85)'; ctx.beginPath(); ctx.arc(n.x, n.y, n.r, 0, 7); ctx.fill();
                }
            }
        };
        resize();
        const ro = new ResizeObserver(resize); ro.observe(canvas);
        const io = new IntersectionObserver(([e]) => { visible = e.isIntersecting; }); io.observe(canvas);
        const onVis = () => { visible = !document.hidden; };
        document.addEventListener('visibilitychange', onVis);
        if (reduce) draw(0); else raf = requestAnimationFrame(frame);
        return () => { cancelAnimationFrame(raf); ro.disconnect(); io.disconnect(); document.removeEventListener('visibilitychange', onVis); };
    }, []);
    return <canvas ref={ref} aria-hidden="true" className={`pointer-events-none absolute inset-0 h-full w-full ${className}`} />;
}
