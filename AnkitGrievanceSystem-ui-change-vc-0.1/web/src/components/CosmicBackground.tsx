import React, { useMemo } from 'react';
// import './cosmic-theme.css';

export function CosmicBackground() {
  const blackHolePos = useMemo(() => {
    const rand = () => 30 + Math.random() * 40;
    return { left: rand(), top: rand() };
  }, []);
  return (
    <div className="cosmic-bg" aria-hidden="true">
      {/* ── Galaxies ── */}
      <div className="cosmic-galaxy-wrapper cosmic-galaxy-wrapper-1">
        <div className="cosmic-galaxy-rotator">
          <div className="cosmic-galaxy-blob" />
        </div>
      </div>

      <div className="cosmic-galaxy-wrapper cosmic-galaxy-wrapper-2">
        <div className="cosmic-galaxy-rotator">
          <div className="cosmic-galaxy-blob" />
        </div>
      </div>

      <div className="cosmic-galaxy-wrapper cosmic-galaxy-wrapper-3">
        <div className="cosmic-galaxy-rotator">
          <div className="cosmic-galaxy-blob" />
        </div>
      </div>

      {/* ── Black Hole ── */}
      <div className="cosmic-blackhole" style={{ '--bh-left': `${blackHolePos.left}%`, '--bh-top': `${blackHolePos.top}%` } as React.CSSProperties}>
        {/* Gravitational lensing glow */}
        <div className="cosmic-blackhole-lens" />

        {/* Outer accretion disk */}
        <div className="cosmic-blackhole-disk" />

        {/* Inner accretion disk */}
        <div className="cosmic-blackhole-disk-inner" />

        {/* Photon ring */}
        <div className="cosmic-blackhole-ring" />

        {/* Event horizon (the void) */}
        <div className="cosmic-blackhole-core" />
      </div>

      {/* ── Stars ── */}
      <div className="cosmic-stars cosmic-stars-1" />
      <div className="cosmic-stars cosmic-stars-2" />
      <div className="cosmic-stars cosmic-stars-3" />

      {/* ── Shooting Stars ── */}
      <div className="cosmic-shooting-star" />
      <div className="cosmic-shooting-star" />
    </div>
  );
}
