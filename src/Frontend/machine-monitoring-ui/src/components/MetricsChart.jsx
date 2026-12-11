import React from 'react';
import { ResponsiveContainer, LineChart, Line, XAxis, YAxis, Tooltip, CartesianGrid } from 'recharts';
import { formatUtc7TimeOnly } from '../utils/formatters';

export const MetricsChart = ({ machineId, hostname, metrics, selectedRange = '24h', onRangeChange }) => {
  const chartData = (metrics || []).map((m) => ({
    time: formatUtc7TimeOnly(m.timestamp),
    cpuUsagePercent: m.cpuUsagePercent,
    memoryUsagePercent: m.memoryUsagePercent,
  }));

  const ranges = [
    { label: '1 Hour', value: '1h' },
    { label: '7 Hours', value: '7h' },
    { label: '24 Hours', value: '24h' },
  ];

  const displayName = hostname || machineId || 'Select Node';

  return (
    <div className="bg-[#FFFFFF] border border-[#E8E8EC] rounded-card p-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-6">
        <div>
          <h2 className="font-display font-bold text-[18px] tracking-[-0.03em] text-[#0A0A0A]">
            Telemetry Snapshot — {displayName}
          </h2>
          <p className="font-sans text-[13px] text-[#6B6B6B]">
            Real-time CPU & Memory load metrics over time
          </p>
        </div>

        <div className="flex items-center gap-3">
          {/* Range Selector Filter */}
          <div className="flex items-center bg-[#FAFAFA] border border-[#E8E8EC] rounded-chip p-1">
            {ranges.map((r) => (
              <button
                key={r.value}
                onClick={() => onRangeChange && onRangeChange(r.value)}
                className={`px-2.5 py-1 text-[11px] font-mono font-medium rounded-chip transition-all ${
                  selectedRange === r.value
                    ? 'bg-[#6366F1] text-[#FFFFFF] shadow-sm'
                    : 'text-[#6B6B6B] hover:text-[#0A0A0A]'
                }`}
              >
                {r.value.toUpperCase()}
              </button>
            ))}
          </div>

          {/* Legend */}
          <div className="hidden md:flex items-center gap-3 text-[12px] font-sans border-l border-[#E8E8EC] pl-3">
            <div className="flex items-center gap-1.5">
              <span className="w-2.5 h-2.5 rounded-full bg-[#6366F1]"></span>
              <span className="text-[#6B6B6B]">CPU</span>
            </div>
            <div className="flex items-center gap-1.5">
              <span className="w-2.5 h-2.5 rounded-full bg-[#10B981]"></span>
              <span className="text-[#6B6B6B]">RAM</span>
            </div>
          </div>
        </div>
      </div>

      <div className="h-[280px] w-full">
        {chartData.length === 0 ? (
          <div className="h-full flex items-center justify-center text-[#9C9C9C] font-sans text-[13px]">
            No historical metrics available for this node ({selectedRange}).
          </div>
        ) : (
          <ResponsiveContainer width="100%" height="100%">
            <LineChart data={chartData} margin={{ top: 10, right: 10, left: -20, bottom: 0 }}>
              <CartesianGrid strokeDasharray="3 3" stroke="#E8E8EC" vertical={false} />
              <XAxis dataKey="time" stroke="#9C9C9C" fontSize={11} tickLine={false} />
              <YAxis stroke="#9C9C9C" fontSize={11} domain={[0, 100]} tickLine={false} />
              <Tooltip
                contentStyle={{
                  backgroundColor: '#FFFFFF',
                  borderColor: '#E8E8EC',
                  borderRadius: '6px',
                  boxShadow: '0 8px 30px rgba(0,0,0,0.08)',
                  fontSize: '12px',
                  fontFamily: 'DM Sans',
                }}
              />
              <Line
                type="monotone"
                dataKey="cpuUsagePercent"
                stroke="#6366F1"
                strokeWidth={2}
                dot={false}
                activeDot={{ r: 4, stroke: '#6366F1', strokeWidth: 2, fill: '#FFFFFF' }}
              />
              <Line
                type="monotone"
                dataKey="memoryUsagePercent"
                stroke="#10B981"
                strokeWidth={2}
                dot={false}
                activeDot={{ r: 4, stroke: '#10B981', strokeWidth: 2, fill: '#FFFFFF' }}
              />
            </LineChart>
          </ResponsiveContainer>
        )}
      </div>
    </div>
  );
};