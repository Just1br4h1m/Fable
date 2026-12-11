'use client';

import React, { useState, useRef } from "react";
import Draggable from 'react-draggable';

interface CommunitiesProps {
    zIndex: number;
    onClose?: () => void;
}

function getRandomPosition() {
    const topPercent = Math.floor(Math.random() * 55) + 8;
    const leftPercent = Math.floor(Math.random() * 55) + 8;
    return {
        top: `${topPercent}%`,
        left: `${leftPercent}%`,
    };
}

export default function Communities({ zIndex, onClose }: CommunitiesProps) {
    const nodeRef = useRef(null);
    
    const [position] = useState(getRandomPosition);

    return (
        <Draggable nodeRef={nodeRef} bounds="parent">
            <section
                ref={nodeRef}
                style={{
                    zIndex,
                    top: position.top,
                    left: position.left,
                    cursor: 'grab'
                }}
                className="absolute w-80 rounded-box bg-base-100 p-6 shadow-lg"
                role="dialog"
                aria-labelledby="panel-title"
            >
                <div className="flex items-center justify-between">
                    <h2 className="text-lg font-semibold" id="panel-title">
                        Communities
                    </h2>
                    <button type="button" onClick={onClose} className="btn btn-sm">
                        Close
                    </button>
                </div>
                <p className="mt-4">Communities</p>
            </section>
        </Draggable>
    );
}