// The dev server sends API requests to the backend, so the browser sees one origin, as behind Caddy in production.
// Aspire passes the address of the API; without Aspire it is the port from the "https" launch profile.
// HTTPS is required: the API issues only Secure cookies and refuses to do it over plain HTTP.
const target = process.env.services__api__https__0 ?? 'https://localhost:7201';

export default {
  // Node.js does not trust the ASP.NET Core development certificate
  '/api': { target, secure: false },
};
