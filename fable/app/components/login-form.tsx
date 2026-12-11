'use client'

import React, {useActionState} from "react"
import Image from "next/image"
import {login} from "@/app/actions/auth";

export function LoginForm({className, ...props}: React.ComponentProps<"div">) {
    const [state, formAction, isPending] = useActionState(login, null);
    
    return (
        <div className={`flex flex-col gap-6  ${className ?? ""}`} {...props}>
            <div className="card bg-base-100 rounded-[10px] border-2 border-gray-300 shadow-xl overflow-hidden">
                <div className="grid p-0 md:grid-cols-2">
                    <form action={formAction} className="card-body p-6 md:p-8">
                        <div className="flex flex-col items-center gap-2 text-center">
                            <h1 className="text-2xl font-bold">Welcome back</h1>
                            <p className="text-balance text-sm text-base-content/70">
                                Login to your Fable account
                            </p>
                        </div>

                        {(state?.error) && (
                            <div role="alert" className="alert alert-error text-sm mt-2">
                                <span>{state?.error}</span>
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
                        </fieldset>

                        <fieldset className="fieldset">
                            <div className="flex items-center justify-between">
                                <label className="label" htmlFor="password">
                                    Password
                                </label>
                                <a href="#" className="link link-hover text-xs">
                                    Forgot your password?
                                </a>
                            </div>
                            <input
                                id="password"
                                type="password"
                                name="password"
                                className="input input-bordered w-full"
                                required
                            />
                        </fieldset>

                        <div className="mt-4">
                            <button 
                                type="submit"
                                disabled={isPending}
                                className="btn btn-lg flex min-h-12.25 w-full items-center justify-center gap-2 rounded-lg border border-ink bg-orange px-4 text-[15px] font-bold text-white shadow-[2px_3px_0_var(--color-ink)] hover:bg-[#5129a4]"
                            >
                                {isPending ? "Logging in..." : "Login"}
                            </button>
                        </div>

                        <div className="divider text-xs text-base-content/60">
                            Or
                        </div>
                        
                        <p className="mt-4 text-center text-sm text-base-content/70">
                            Don&apos;t have an account?{" "}
                            <a href="/signup" className="link link-primary">
                                Sign up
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
                By clicking login, you agree to our{" "}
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
    )
}