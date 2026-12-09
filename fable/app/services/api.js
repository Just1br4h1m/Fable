const BASE_URL = process.env.NEXT_PUBLIC_API_URL || 'https://localhost:7160/api';
let refreshPromise = null;

async function refreshToken() {
    if (!refreshPromise) {
        refreshPromise = fetch(`${BASE_URL}/auth/refresh`, {
            method: 'POST',
            credentials: 'include',
            headers: { 'X-CSRF': '1' },
        })
            .then((res) => {
                if (!res.ok) throw new Error("Refresh failed");
                return res;
            })
            .finally(() => {
                refreshPromise = null;
            })
    }
    return refreshPromise;
}

async function request(endpoint, options, hasRetried) {
    const response = await fetch(`${BASE_URL}${endpoint}`, {
        ...options,
        credentials: 'include',
        headers: {
            'Content-Type': 'application/json',
            'X-CSRF': '1',
            ...options.headers,
        }
    });

    if (response.status === 401) {
        if (hasRetried) {
            throw new Error('Authentication failed after token refresh');
        }

        await refreshToken();
        return request(endpoint, options, true);
    }

    if (!response.ok) {
        window.location.href = '/bff/login';
        throw new Error(`API error: ${response.status}`);
    }

    if (response.status === 204) return undefined;
    return response.json();
}

export async function api(endpoint, options = {}) {
    return request(endpoint, options, false);
}