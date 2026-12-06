/** Fail fast with a useful message when the API is not running, instead of every test timing out on login. */
export default async function globalSetup() {
  const apiUrl = process.env.E2E_API_URL ?? "http://localhost:5298";
  try {
    const response = await fetch(`${apiUrl}/healthcheck`);
    if (!response.ok) throw new Error(`HTTP ${response.status}`);
  } catch (error) {
    throw new Error(
      `The VoxSpend API is not reachable at ${apiUrl} (${String(error)}). ` +
        "Start Postgres and the API first; see docs/TESTING.md, section \"End-to-end tests\"."
    );
  }
}
