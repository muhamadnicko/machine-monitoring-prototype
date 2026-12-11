/**
 * Formats a UTC ISO string into formatted WIB (UTC+7) Date & Time.
 */
export const formatUtc7DateTime = (utcDateString) => {
    if (!utcDateString) return 'N/A';

    const date = new Date(utcDateString);
    if (isNaN(date.getTime())) return 'Invalid Date';

    return new Intl.DateTimeFormat('en-GB', {
        timeZone: 'Asia/Jakarta',
        year: 'numeric',
        month: '2-digit',
        day: '2-digit',
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit',
        hour12: false,
    }).format(date) + ' WIB';
};

/**
 * Extracts HH:mm:ss in UTC+7 for Recharts timeline X-axis labels.
 */
export const formatUtc7TimeOnly = (utcDateString) => {
    if (!utcDateString) return '';

    const date = new Date(utcDateString);
    if (isNaN(date.getTime())) return '';

    return new Intl.DateTimeFormat('en-GB', {
        timeZone: 'Asia/Jakarta',
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit',
        hour12: false,
    }).format(date);
};

/**
 * Formats bytes to readable GB/MB units.
 */
export const formatBytes = (bytes) => {
    if (bytes === 0 || !bytes) return '0 B';
    const k = 1024;
    const sizes = ['B', 'KB', 'MB', 'GB', 'TB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
};