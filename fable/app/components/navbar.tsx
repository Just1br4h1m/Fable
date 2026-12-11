"use client";

import { useEffect, useState } from "react";
import { MessagesCircle, Tickets, UserGroup } from "lucide-react";

interface NavbarProps {
    onOpenMessages?: () => void;
    onOpenCommunities?: () => void;
    onOpenEvents?: () => void;
}

export default function NavigationBar(
    {onOpenMessages, onOpenCommunities, onOpenEvents
    }: NavbarProps) {
    const [time, setTime] = useState<Date | null>(null);
    
    useEffect(() => {
        const updateTime = () => setTime(new Date());
        updateTime();
        const timer = window.setInterval(updateTime, 1000);
        return () => window.clearInterval(timer);
    }, []);
    
    const formattedTime = time?.toLocaleTimeString([], {
        weekday: "short",
        hour: "2-digit",
        minute: "2-digit",
    }) ?? "--";
    
    return (
        <div className="navbar bg-base-100 border-2">
            <div className="navbar-start">
                <button className="btn w-40">Start</button>
            </div>

            <div className="navbar-center gap-2">
                <button
                    aria-label="Open messages"
                    className="btn btn-square"
                    onClick={onOpenMessages}
                >
                    <MessagesCircle />
                </button>
                
                <button
                    aria-label="Open users"
                    className="btn btn-square"
                    onClick={onOpenCommunities}
                >
                    <UserGroup />
                </button>

                <button
                    aria-label="Open tickets"
                    className="btn btn-square"
                    onClick={onOpenEvents}
                >
                    <Tickets />
                </button>
                
            </div>
            
            <div className="navbar-end">
                <ul className="menu menu-horizontal px-1">
                    <li>{formattedTime}</li>
                </ul>
            </div>
        </div>
    )
}