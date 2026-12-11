import React from 'react';
import { formatUtc7DateTime, formatBytes } from '../utils/formatters';

export const MachineOverview = ({ machines, selectedMachineId, onSelectMachine }) => {
    return (
        <div className="bg-[#FFFFFF] border border-[#E8E8EC] rounded-card overflow-hidden transition-all">
            <div className="px-6 py-4 border-b border-[#E8E8EC] flex items-center justify-between">
                <div>
                    <h2 className="font-display font-bold text-[18px] tracking-[-0.03em] text-[#0A0A0A]">
                        Infrastructure Workstations
                    </h2>
                    <p className="font-sans text-[13px] text-[#6B6B6B]">
                        Active telemetry collection nodes across cluster
                    </p>
                </div>
                <span className="font-mono text-[11px] uppercase tracking-wider text-[#9C9C9C] bg-[#FAFAFA] px-2.5 py-1 border border-[#E8E8EC] rounded-chip">
                    {machines.length} Total Nodes
                </span>
            </div>

            <div className="overflow-x-auto">
                <table className="w-full text-left border-collapse">
                    <thead>
                        <tr className="border-b border-[#E8E8EC] bg-[#FAFAFA] text-[#6B6B6B] font-mono text-[11px] uppercase tracking-wider">
                            <th className="px-6 py-3 font-medium">Node ID / Hostname</th>
                            <th className="px-6 py-3 font-medium">Status</th>
                            <th className="px-6 py-3 font-medium">CPU Load</th>
                            <th className="px-6 py-3 font-medium">RAM Usage</th>
                            <th className="px-6 py-3 font-medium">Combined Free Storage</th>
                            <th className="px-6 py-3 font-medium">Last Telemetry (UTC+7)</th>
                        </tr>
                    </thead>
                    <tbody className="divide-y divide-[#E8E8EC] text-[14px]">
                        {machines.length === 0 ? (
                            <tr>
                                <td colSpan={6} className="px-6 py-12 text-center text-[#9C9C9C] font-sans">
                                    No active machines reporting telemetry.
                                </td>
                            </tr>
                        ) : (
                            machines.map((m) => {
                                const isSelected = m.machineId === selectedMachineId;
                                return (
                                    <tr
                                        key={m.machineId}
                                        onClick={() => onSelectMachine(m.machineId)}
                                        className={`cursor-pointer transition-colors hover:bg-[#FAFAFA] ${isSelected ? 'bg-[#6366F1]/[0.03]' : ''
                                            }`}
                                    >
                                        <td className="px-6 py-4">
                                            <div className="flex flex-col">
                                                <div className="flex items-center gap-2">
                                                    <span className="font-mono font-medium text-[#0A0A0A]">
                                                        {m.hostname || m.machineId}
                                                    </span>
                                                    {isSelected && (
                                                        <span className="w-1.5 h-1.5 rounded-full bg-[#6366F1]"></span>
                                                    )}
                                                </div>
                                                <span className="font-mono text-[11px] text-[#9C9C9C] mt-0.5">
                                                    ID: {m.machineId}
                                                </span>
                                            </div>
                                        </td>
                                        <td className="px-6 py-4">
                                            {m.isOnline ? (
                                                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[12px] font-medium bg-[#10B981]/10 text-[#10B981]">
                                                    <span className="w-1.5 h-1.5 rounded-full bg-[#10B981] animate-pulse"></span>
                                                    Online
                                                </span>
                                            ) : (
                                                <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[12px] font-medium bg-[#EF4444]/10 text-[#EF4444]">
                                                    <span className="w-1.5 h-1.5 rounded-full bg-[#EF4444]"></span>
                                                    Offline
                                                </span>
                                            )}
                                        </td>
                                        <td className="px-6 py-4 font-mono text-[#0A0A0A]">
                                            {m.latestCpuPct}%
                                        </td>
                                        <td className="px-6 py-4 font-mono text-[#0A0A0A]">
                                            {m.latestMemPct}%
                                        </td>
                                        <td className="px-6 py-4 font-mono text-[#6B6B6B]">
                                            {formatBytes(m.totalFreeDiskBytes)}
                                        </td>
                                        <td className="px-6 py-4 font-mono text-[12px] text-[#9C9C9C]">
                                            {formatUtc7DateTime(m.lastSeen)}
                                        </td>
                                    </tr>
                                );
                            })
                        )}
                    </tbody>
                </table>
            </div>
        </div>
    );
};