import React from 'react';
import { formatBytes } from '../utils/formatters';

export const DriveBreakdown = ({ machineId, hostname, drives }) => {
  const displayName = hostname || machineId || 'Selected Node';

  return (
    <div className="bg-[#FFFFFF] border border-[#E8E8EC] rounded-card p-6">
      <div className="mb-4">
        <h2 className="font-display font-bold text-[18px] tracking-[-0.03em] text-[#0A0A0A]">
          Logical Storage Drives
        </h2>
        <p className="font-sans text-[13px] text-[#6B6B6B]">
          Disk capacity and allocation for <span className="font-mono text-[#0A0A0A] font-medium">{displayName}</span>
        </p>
      </div>

      <div className="space-y-4">
        {!drives || drives.length === 0 ? (
          <p className="text-[13px] text-[#9C9C9C] font-sans py-4">
            No logical drive telemetry reported for this node.
          </p>
        ) : (
          drives.map((d, idx) => {
            const total = d.totalBytes || 1;
            const used = d.usedBytes || 0;
            const free = d.freeBytes || 0;
            const usedPct = Math.min(100, Math.max(0, (used / total) * 100));
            const freePct = 100 - usedPct;

            const isWarning = freePct < 15;

            return (
              <div key={idx} className="p-3 border border-[#E8E8EC] rounded-panel bg-[#FAFAFA] space-y-2">
                <div className="flex items-center justify-between text-[13px]">
                  <div className="flex items-center gap-2">
                    <span className="font-mono font-bold text-[#0A0A0A] bg-[#FFFFFF] px-2 py-0.5 border border-[#E8E8EC] rounded-chip">
                      {d.driveName}
                    </span>
                    <span className="font-mono text-[12px] text-[#6B6B6B]">
                      {formatBytes(used)} / {formatBytes(total)}
                    </span>
                  </div>
                  <span className={`font-mono text-[12px] font-medium ${isWarning ? 'text-[#EF4444]' : 'text-[#10B981]'}`}>
                    {freePct.toFixed(1)}% Free ({formatBytes(free)})
                  </span>
                </div>

                {/* Disk Bar Visualizer */}
                <div className="w-full h-2.5 bg-[#E8E8EC] rounded-full overflow-hidden flex">
                  <div
                    style={{ width: `${usedPct}%` }}
                    className={`h-full transition-all duration-500 ${
                      isWarning ? 'bg-[#EF4444]' : 'bg-[#6366F1]'
                    }`}
                  />
                </div>
              </div>
            );
          })
        )}
      </div>
    </div>
  );
};