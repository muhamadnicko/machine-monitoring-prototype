import axios from 'axios';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5007/api/v1';

const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

export const fetchMachines = async () => {
  const response = await apiClient.get('/machines');
  return response.data;
};

export const fetchMachineMetrics = async (machineId, range = '24h') => {
  const response = await apiClient.get(`/machines/${machineId}/metrics`, {
    params: { range },
  });
  return response.data;
};

export const fetchMachineProjects = async (machineId) => {
  try {
    const response = await apiClient.get(`/projects/${machineId}`);
    return response.data;
  } catch (err) {
    // If per-machine endpoint doesn't exist (404), fall back to global projects
    if (err.response && err.response.status === 404) {
      const globalResponse = await apiClient.get('/projects');
      return globalResponse.data;
    }
    throw err;
  }
};

export const fetchProjects = async () => {
  const response = await apiClient.get('/projects');
  return response.data;
};

export const fetchMachineDrives = async (machineId) => {
  const response = await apiClient.get(`/machines/${machineId}/drives`);
  return response.data;
};