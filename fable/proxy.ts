import { NextResponse } from 'next/server'
import type { NextRequest } from 'next/server'
import {jwtVerify} from "jose";

const secretKey = new TextEncoder().encode(process.env.JWT_SECRET);

export async function proxy(request: NextRequest) {
    const token = request.cookies.get('session_token')?.value;

    if (!token) {
        return NextResponse.redirect(new URL('/login', request.url))
    }
    
    try {
        await jwtVerify(token, secretKey);
        return NextResponse.next();
    } catch {
        const response = NextResponse.redirect(new URL('/login', request.url));
        response.cookies.delete('session_token');
        return response;
    }
}

export const config = {
    matcher: ['/dashboard/:path*'],
}