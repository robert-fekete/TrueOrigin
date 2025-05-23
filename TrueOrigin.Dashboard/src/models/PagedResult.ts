interface PagedResult<T> {

    items: T[],
    pagingToken: string | null
}

export default PagedResult;