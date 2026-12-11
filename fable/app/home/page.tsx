"use client";

import NavigationBar from "@/app/components/navbar";
import { useState } from "react";
import Messages from "@/app/components/navbar/messages";
import Communities from "@/app/components/navbar/communities";
import Events from "@/app/components/navbar/events";

export default function HomePage() {
    const [showMessages, setShowMessages] = useState(false);
    const [showCommunities, setShowCommunities] = useState(false);
    const [showEvents, setShowEvents] = useState(false);
    
    return (
        <div className="flex min-h-svh flex-col">
            <main className="dot-grid relative flex-1 bg-[#faf8f1]">
                {showMessages && (
                    <Messages
                        zIndex={40}
                        onClose={() => setShowMessages(false)}
                    />
                )}

                {showCommunities && (
                    <Communities
                        zIndex={40}
                        onClose={() => setShowCommunities(false)}
                    />
                )}

                {showEvents && (
                    <Events
                        zIndex={40}
                        onClose={() => setShowEvents(false)}
                    />
                )}
            </main>
            
            <NavigationBar 
                onOpenMessages={() => setShowMessages(true)} 
                onOpenCommunities={() => setShowCommunities(true)}
                onOpenEvents={() => setShowEvents(true)}
            />
        </div>
    )
}