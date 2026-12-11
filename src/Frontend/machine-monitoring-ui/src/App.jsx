import React, { useEffect, useState } from 'react';
import { MachineOverview } from './components/MachineOverview';
import { MetricsChart } from './components/MetricsChart';
import { ProjectBreakdown } from './components/ProjectBreakdown';
import { DriveBreakdown } from './components/DriveBreakdown';
import { formatUtc7DateTime } from './utils/formatters';
import { fetchMachines, fetchMachineMetrics, fetchMachineProjects, fetchMachineDrives } from './api/client';

export function App() {
  const [machines, setMachines] = useState([]);
  const [selectedMachineId, setSelectedMachineId] = useState(null); // Null on initial load
  const [selectedRange, setSelectedRange] = useState('24h');
  const [metrics, setMetrics] = useState([]);
  const [projects, setProjects] = useState([]);
  const [drives, setDrives] = useState([]);
  const [lastRefreshed, setLastRefreshed] = useState(new Date().toISOString());

  const selectedMachine = machines.find((m) => m.machineId === selectedMachineId);
  const currentHostname = selectedMachine?.hostname || selectedMachineId;

  const handleFetchMachines = async () => {
    try {
      const data = await fetchMachines();
      setMachines(data);
    } catch (err) {
      console.error('Failed to fetch machines:', err);
    } finally {
      setLastRefreshed(new Date().toISOString());
    }
  };

  const handleFetchMachineDetails = async (machineId, range) => {
    if (!machineId) return;

    const [metricsResult, projectsResult, drivesResult] = await Promise.allSettled([
      fetchMachineMetrics(machineId, range),
      fetchMachineProjects(machineId),
      fetchMachineDrives(machineId),
    ]);

    if (metricsResult.status === 'fulfilled') {
      const data = metricsResult.value;
      setMetrics(Array.isArray(data) ? data : data?.metrics || []);
    } else {
      setMetrics([]);
    }

    if (projectsResult.status === 'fulfilled') {
      const data = projectsResult.value;
      setProjects(Array.isArray(data) ? data : data?.projects || []);
    } else {
      setProjects([]);
    }

    if (drivesResult.status === 'fulfilled') {
      const data = drivesResult.value;
      setDrives(Array.isArray(data) ? data : []);
    } else {
      setDrives([]);
    }
  };

  useEffect(() => {
    handleFetchMachines();
    const interval = setInterval(handleFetchMachines, 10000);
    return () => clearInterval(interval);
  }, []);

  useEffect(() => {
    if (selectedMachineId) {
      handleFetchMachineDetails(selectedMachineId, selectedRange);
    }
  }, [selectedMachineId, selectedRange]);

  return (
    <div className="min-h-screen bg-[#FAFAFA] text-[#0A0A0A] font-sans">
      {/* Header Nav */}
      <nav className="sticky top-0 z-50 h-[56px] bg-[#FFFFFF]/80 backdrop-blur border-b border-[#E8E8EC] px-6 flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="w-3 h-3 bg-[#6366F1] rounded-chip"></div>
          <span className="font-display font-bold text-[16px] tracking-[-0.03em] text-[#0A0A0A]">
            MACHINE MONITORING
          </span>
        </div>

        <div className="flex items-center gap-4">
          <span className="font-mono text-[12px] text-[#9C9C9C]">
            Refreshed: {formatUtc7DateTime(lastRefreshed)}
          </span>
          <button
            onClick={handleFetchMachines}
            className="px-3 py-1.5 bg-[#6366F1] text-[#FFFFFF] hover:bg-[#4F46E5] text-[13px] font-medium rounded-btn transition-all shadow-indigo-glow active:translate-y-[1px]"
          >
            Sync Telemetry
          </button>
        </div>
      </nav>

      {/* Main View Area */}
      <main className="max-w-[1280px] mx-auto px-6 py-8 space-y-8">
        <MachineOverview
          machines={machines}
          selectedMachineId={selectedMachineId}
          onSelectMachine={setSelectedMachineId}
        />

        {selectedMachineId && (
          <div className="bg-[#FFFFFF] border-2 border-[#6366F1]/30 rounded-card p-6 shadow-xl shadow-[#6366F1]/5 space-y-6 transition-all duration-300 animate-fadeIn">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between pb-2 border-b border-[#E8E8EC] gap-3">
              <div className="flex items-center gap-3">
                <div className="p-2 bg-[#6366F1]/10 rounded-panel text-[#6366F1]">
                  <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M9 3v2m6-2v2M9 19v2m6-2v2M5 9H3m2 6H3m18-6h-2m2 6h-2M7 19h10a2 2 0 002-2V7a2 2 0 00-2-2H7a2 2 0 00-2 2v10a2 2 0 002 2zM9 9h6v6H9V9z" />
                  </svg>
                </div>
                <div>
                  <div className="flex items-center gap-2">
                    <span className="font-mono text-[11px] font-bold text-[#6366F1] uppercase tracking-wider bg-[#6366F1]/10 px-2 py-0.5 rounded-chip">
                      Selected Node Details
                    </span>
                    <span className="font-display font-bold text-[20px] text-[#0A0A0A]">
                      {currentHostname}
                    </span>
                  </div>
                  <p className="font-mono text-[12px] text-[#9C9C9C] mt-0.5">
                    Hardware ID: {selectedMachineId}
                  </p>
                </div>
              </div>

              <button
                onClick={() => setSelectedMachineId(null)}
                className="self-start sm:self-auto px-3 py-1.5 text-[12px] font-mono text-[#6B6B6B] hover:text-[#0A0A0A] bg-[#FAFAFA] border border-[#E8E8EC] hover:bg-[#E8E8EC]/50 rounded-chip transition-all"
              >
                Close View ✕
              </button>
            </div>

            {/* Metrics Graph */}
            <MetricsChart
              machineId={selectedMachineId}
              hostname={currentHostname}
              metrics={metrics}
              selectedRange={selectedRange}
              onRangeChange={setSelectedRange}
            />

            <div className="grid grid-cols-1 md:grid-cols-2 gap-6 items-start">
              <DriveBreakdown
                machineId={selectedMachineId}
                hostname={currentHostname}
                drives={drives}
              />
              <ProjectBreakdown
                machineId={selectedMachineId}
                hostname={currentHostname}
                projects={projects}
              />
            </div>
          </div>
        )}
      </main>
    </div>
  );
}

export default App;