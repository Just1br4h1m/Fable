'use server'

import { redirect } from 'next/navigation';
import { cookies } from 'next/headers';

const DOTNET_API_URL = process.env.DOTNET_API_URL || 'https://localhost:7160/api';

interface CookieOptions {
    httpOnly: boolean;
    secure: boolean;
    path: string;
    maxAge?: number;
    expires?: Date;
    sameSite?: 'lax' | 'strict' | 'none';
}

async function applySetCookieHeaders(headers: Headers) {
    const cookieStore = await cookies();

    for (const cookieString of headers.getSetCookie()) {
        const [nameValue, ...attributes] = cookieString.split('; ');
        const separatorIndex = nameValue.indexOf('=');

        if (separatorIndex === -1) continue;

        const name = nameValue.slice(0, separatorIndex);
        const value = nameValue.slice(separatorIndex + 1);
        const options: CookieOptions = {
            httpOnly: true,
            secure: process.env.NODE_ENV === 'production',
            path: '/',
        };

        for (const attribute of attributes) {
            const separator = attribute.indexOf('=');
            const key = separator === -1 ? attribute : attribute.slice(0, separator);
            const val = separator === -1 ? undefined : attribute.slice(separator + 1);
            const lowerKey = key.toLowerCase();

            if (lowerKey === 'max-age' && val) options.maxAge = Number(val);
            if (lowerKey === 'expires' && val) options.expires = new Date(val);
            if (lowerKey === 'path' && val) options.path = val;
            if (lowerKey === 'samesite' && val) {
                const sameSite = val.toLowerCase();
                if (sameSite === 'lax' || sameSite === 'strict' || sameSite === 'none') {
                    options.sameSite = sameSite;
                }
            }
        }

        cookieStore.set(name, value, options);
    }
}

export async function signup(formData: FormData) {
    const email = formData.get('email');
    const password = formData.get('password');
    const displayName = formData.get('displayName');
    const userName = formData.get('username');
    const telephone = formData.get('telephone');
    const dateOfBirth = formData.get('dateOfBirth');
    const rawGender = formData.get('gender');

    const parsedGender =
        rawGender !== null && rawGender !== '' && !Number.isNaN(Number(rawGender))
            ? Number(rawGender)
            : 0;

    const payload = {
        displayName: displayName,
        username: userName,
        gender: parsedGender,
        dateOfBirth: dateOfBirth,
        telephone: telephone,
        email: email,
        password: password,
    };

    const res = await fetch(`${DOTNET_API_URL}/auth/register`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
        cache: 'no-store',
    });

    if (!res.ok) {
        return { error: 'Registration failed.' };
    }

    redirect('/login');
}

export async function login(formData: FormData) {
    const email = formData.get('email');
    const password = formData.get('password');

    const res = await fetch(`${DOTNET_API_URL}/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email, password }),
        cache: 'no-store',
    });

    if (!res.ok) {
        return { error: 'Invalid email or password' };
    }

    await applySetCookieHeaders(res.headers);

    redirect('/home');
}

export async function logout() {
    const cookieStore = await cookies();
    const refreshToken = cookieStore.get('refresh_token')?.value;

    const res = await fetch(`${DOTNET_API_URL}/auth/logout`, {
        method: 'POST',
        headers: refreshToken
            ? { Cookie: `refresh_token=${refreshToken}` }
            : {},
        cache: 'no-store',
    });

    if (!res.ok) {
        return { error: 'An error occurred.' };
    }

    await applySetCookieHeaders(res.headers);

    redirect('/login');
}