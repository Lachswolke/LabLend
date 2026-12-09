export class ApiError extends Error {
  constructor(status, problem) {
    const errors = Object.values(problem?.errors ?? {}).flat();
    super([problem?.title || "Anfrage fehlgeschlagen", ...errors, problem?.detail].filter(Boolean).join("\n"));
    this.name = "ApiError";
    this.status = status;
  }
}

export async function api(path, { method = "GET", body, query } = {}) {
  const params = new URLSearchParams(Object.entries(query ?? {}).filter(([, value]) => value !== "" && value != null));
  const url = "/api" + path + (params.size ? "?" + params : "");
  let response;
  try {
    response = await fetch(url, {
      method,
      headers: body === undefined ? { Accept: "application/json" } : { Accept: "application/json", "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body)
    });
  } catch {
    throw new ApiError(0, { title: "Keine Verbindung zum Frontend-Server." });
  }
  if (response.status === 204) return null;
  const raw = await response.text();
  let payload = null;
  try { payload = raw ? JSON.parse(raw) : null; } catch { /* Non-JSON gateway error. */ }
  if (!response.ok) throw new ApiError(response.status, payload);
  if (payload === null) throw new ApiError(502, { title: "Ungültige Antwort vom Backend." });
  return payload;
}
