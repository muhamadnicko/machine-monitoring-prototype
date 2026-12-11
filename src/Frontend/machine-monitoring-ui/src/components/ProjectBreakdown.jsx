import React from 'react';
import { formatBytes, formatUtc7DateTime } from '../utils/formatters';

export const ProjectBreakdown = ({ machineId, hostname, projects }) => {
  const displayName = hostname || machineId || 'Selected Node';

  return (
    <div className="bg-[#FFFFFF] border border-[#E8E8EC] rounded-card p-6">
      <div className="mb-4">
        <h2 className="font-display font-bold text-[18px] tracking-[-0.03em] text-[#0A0A0A]">
          Project Directories
        </h2>
        <p className="font-sans text-[13px] text-[#6B6B6B]">
          Tracked repository storage for <span className="font-mono text-[#0A0A0A] font-medium">{displayName}</span>
        </p>
      </div>

      <div className="space-y-3">
        {!projects || projects.length === 0 ? (
          <p className="text-[13px] text-[#9C9C9C] font-sans py-4">
            No project folders detected on this node.
          </p>
        ) : (
          projects.map((p, idx) => (
            <div
              key={idx}
              className="p-3 border border-[#E8E8EC] rounded-panel hover:border-[#6366F1]/30 transition-colors bg-[#FAFAFA]"
            >
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-2 overflow-hidden mr-2">
                  <svg className="w-4 h-4 text-[#6366F1] shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M3 7v10a2 2 0 002 2h14a2 2 0 002-2V9a2 2 0 00-2-2h-6l-2-2H5a2 2 0 00-2 2z" />
                  </svg>
                  <span className="font-mono text-[13px] font-medium text-[#0A0A0A] truncate">
                    {p.projectName}
                  </span>
                </div>
                <span className="font-mono text-[12px] text-[#6B6B6B] shrink-0">
                  {formatBytes(p.sizeBytes)}
                </span>
              </div>

              {p.timestamp && (
                <div className="mt-1 text-right">
                  <span className="font-mono text-[10px] text-[#9C9C9C]">
                    Updated: {formatUtc7DateTime(p.timestamp)}
                  </span>
                </div>
              )}
            </div>
          ))
        )}
      </div>
    </div>
  );
};