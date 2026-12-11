'use client'

import React, {useActionState, useState} from "react";
import { signup } from "@/app/actions/auth";
import Image from "next/image";
import { Gender } from "@/app/enums/gender";

export function SignupForm({ className, ...props }: React.ComponentProps<"div">) {
    const [state, formAction, isPending] = useActionState(signup, null);
    const [password, setPassword] = useState("");
    const [confirmPassword, setConfirmPassword] = useState("");
    const [passwordError, setPasswordError] = useState<string | null>(null);

    const genderLabels: Record<Gender, string> = {
        [Gender.Male]: 'Male',
        [Gender.Female]: 'Female',
        [Gender.NonBinary]: 'Non Binary',
        [Gender.NotSpecified]: 'Other'
    };

    const handleSubmit = (e: React.FormEvent<HTMLFormElement>) => {
        if (password !== confirmPassword) {
            e.preventDefault();
            setPasswordError("Passwords do not match.");
            return;
        }
        setPasswordError(null);
    };
    
    return (
        <div className={`flex flex-col gap-6  ${className ?? ""}`} {...props}>
            <div className="card bg-base-100 rounded-[10px] border-2 border-gray-300 shadow-xl overflow-hidden">
                <div className="grid p-0 md:grid-cols-2">
                    <form action={formAction} onSubmit={handleSubmit} className="card-body p-6 md:p-8">
                        <div className="flex flex-col items-center gap-2 text-center">
                            <h1 className="text-2xl font-bold">Create your account</h1>
                            <p className="text-balance text-sm text-base-content/70">
                                Enter your personal details below to create your account
                            </p>
                        </div>

                        {(passwordError || state?.error) && (
                            <div role="alert" className="alert alert-error text-sm mt-2">
                                <span>{passwordError ?? state?.error}</span>
                            </div>
                        )}

                        <fieldset className="fieldset mt-4">
                            <label className="label" htmlFor="email">
                                Email
                            </label>
                            <input
                                id="email"
                                type="email"
                                name="email"
                                placeholder="m@example.com"
                                className="input input-bordered w-full"
                                required
                            />
                            <p className="label">We&apos;ll use this to contact you. We will not share your
                                email with anyone else.</p>
                        </fieldset>

                        <div className="grid grid-cols-2 gap-4">
                            <fieldset className="fieldset">
                                <div className="flex items-center justify-between">
                                    <label className="label" htmlFor="password">
                                        Password
                                    </label>
                                </div>
                                <input
                                    id="password"
                                    type="password"
                                    name="password"
                                    value={password}
                                    onChange={(e) => setPassword(e.target.value)}
                                    className="input input-bordered w-full"
                                    required
                                />
                                <p className="label">Must be at least 8 characters long.</p>
                            </fieldset>

                            <fieldset className="fieldset">
                                <div className="flex items-center justify-between">
                                    <label className="label" htmlFor="confirm-password">
                                        Confirm Password
                                    </label>
                                </div>
                                <input
                                    id="confirm-password"
                                    type="password"
                                    name="confirmPassword"
                                    value={confirmPassword}
                                    onChange={(e) => setConfirmPassword(e.target.value)}
                                    className="input input-bordered w-full"
                                    required
                                />
                            </fieldset>
                        </div>
                        
                        <fieldset className="fieldset">
                            <div className="flex items-center justify-between">
                                <label className="label" htmlFor="userName">
                                    Username
                                </label>
                            </div>
                            <input
                                id="userName"
                                type="text"
                                name="userName"
                                className="input input-bordered w-full"
                                required
                            />
                        </fieldset>

                        <fieldset className="fieldset">
                            <div className="flex items-center justify-between">
                                <label className="label" htmlFor="gender">
                                    Gender
                                </label>
                            </div>
                            <select
                                id="gender"
                                name="gender"
                                className="select input w-full rounded-lg"
                            >
                                {Object.values(Gender)
                                    .filter((value): value is Gender => typeof value === "number")
                                    .map((value) => (
                                    <option key={value} value={value}>
                                        {genderLabels[value]}
                                    </option>
                                    ))}
                            </select>
                        </fieldset>

                        <fieldset className="fieldset">
                            <div className="flex items-center justify-between">
                                <label className="label" htmlFor="telephone">
                                    Telephone Number
                                </label>
                            </div>
                            <input
                                id="telephone"
                                type="text"
                                name="telephone"
                                className="input input-bordered w-full"
                                required
                            />
                        </fieldset>

                        <fieldset className="fieldset">
                            <div className="flex items-center justify-between">
                                <label className="label" htmlFor="dateOfBirth">
                                    Date of Birth
                                </label>
                            </div>
                            <input
                                id="dateOfBirth"
                                type="date"
                                name="dateOfBirth"
                                className="input input-bordered w-full"
                                required
                            />
                        </fieldset>


                        <div className="mt-4">
                            <button
                                type="submit"
                                disabled={isPending}
                                className="btn btn-lg flex min-h-12 w-full items-center justify-center gap-2 rounded-lg border border-ink bg-orange px-4 text-[15px] font-bold text-white shadow-[2px_3px_0_var(--color-ink)] hover:bg-[#5129a4] disabled:opacity-60"
                            >
                                {isPending ? "Signing up..." : "Signup"}
                            </button>
                        </div>

                        <div className="divider text-xs text-base-content/60">
                            Or
                        </div>

                        <p className="mt-4 text-center text-sm text-base-content/70">
                            Already have an account?{" "}
                            <a href="/login" className="link link-primary">
                                Login
                            </a>
                        </p>
                    </form>

                    <div className="relative hidden bg-base-200 md:block">
                        <Image
                            src="/placeholder.svg"
                            alt="Image"
                            fill
                            sizes="(min-width: 768px) 50vw, 0px"
                            className="object-cover"
                        />
                    </div>
                </div>
            </div>

            <p className="px-6 text-center text-xs text-base-content/60">
                By clicking signup, you agree to our{" "}
                <a href="#" className="link link-hover underline">
                    Terms of Service
                </a>{" "}
                and{" "}
                <a href="#" className="link link-hover underline">
                    Privacy Policy
                </a>
                .
            </p>
        </div>
    );
}