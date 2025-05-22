import ErrorDetails from "./ErrorDetails"

interface ApiResponse<T> {
    success: boolean,
    data: T,
    error: ErrorDetails
}

export default ApiResponse