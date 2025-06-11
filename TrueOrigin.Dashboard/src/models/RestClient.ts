import ApiResponse from "./ApiResponse";
import PagedResult from "./PagedResult";

class RestClient {

    public async fetchData<T>(url: string, signal: AbortSignal): Promise<T> {

        // console.log(url);
        const res = await fetch(url, {
            signal: signal,
        });
        const json = (await res.json()) as ApiResponse<T>;
        if (json.success) {
            // console.log(json.data);
            return json.data;
        } else {
            console.error(json.error);
            throw new Error(json.error.message);
        }
    }

    public async fetchDataWithQuery<T>(baseUrl: string, params: Record<string, any>, signal: AbortSignal): Promise<T> {

        const url = new URL(baseUrl);

        Object.entries(params).forEach(([key, value]) => {
            if (value !== undefined) {
                url.searchParams.append(key, value?.toString());
            }
        })

        // console.log(url);
        const res = await fetch(url.toString(), {
            signal: signal,
        });
        const json = (await res.json()) as ApiResponse<T>;
        if (json.success) {
            // console.log(json.data);
            return json.data;
        } else {
            console.error(json.error);
            throw new Error(json.error.message);
        }
    }

    public async fetchPagedData<T>(baseUrl: string, params: Record<string, any>, signal: AbortSignal): Promise<T[]> {

        const url = new URL(baseUrl);

        this.addQueryParameters(params, url);

        let hasMore = true;
        let pagingToken: string | null = null;
        const result: T[] = [];
        while (hasMore) {
            if (pagingToken !== null) {
                url.searchParams.set("pagingToken", pagingToken);
            }
            // console.log(url);
            
            const res = await fetch(url.toString(), {
                signal: signal,
            });

            const json = (await res.json()) as ApiResponse<PagedResult<T>>;
            
            if (json.success) {
                hasMore = json.data.pagingToken !== null;
                pagingToken = json.data.pagingToken;
                result.push(...json.data.items.map((item) => ({
                    ...item,
                    timestamp: new Date(item.timestamp)
                })));
            } else {
                console.error(json.error);
                throw new Error(json.error.message);
            }
        }

        // console.log(result);
        return result;
    }

    public async postData<T>(url: string, body: Record<string, object>, signal: AbortSignal): Promise<T> {

        // console.log(url);
        const res = await fetch(url, {
            method: 'POST',
            headers: {
            'Content-Type': 'application/json',
            },
            signal: signal,
            body: JSON.stringify(body)
        });
        const json = (await res.json()) as ApiResponse<T>;
        if (json.success) {
            // console.log(json.data);
            return json.data;
        } else {
            console.error(json.error);
            throw new Error(json.error.message);
        }
    }


    private addQueryParameters(params: Record<string, any>, url: URL) {
        Object.entries(params).forEach(([key, value]) => {
            if (value !== undefined) {
                if (Array.isArray(value)) {
                    value.forEach((v) => {
                        url.searchParams.append(key, v.toString());
                    })
                }
                else {
                    url.searchParams.append(key, value.toString());
                }
            }
        });
    }
    // private async PostData(url: string, data: any): Promise<Response> {
    //     console.log(data);
    //     return await fetch(url, { method: "POST", headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(data) });
    // }
}

export default RestClient;