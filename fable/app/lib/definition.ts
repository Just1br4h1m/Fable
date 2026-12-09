export type FormState =
    | {
    errors?: {
        email?: string[]
        password?: string[]
        first_name?: string[]
        last_name?: string[]
        telephone?: string[]
    }
    message?: string
}
    | undefined