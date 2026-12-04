import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const home = process.env.FREE_LLM_HOME;
const routerRoot = process.argv[2]
  ? pathToFileURL(path.resolve(process.argv[2]) + path.sep)
  : new URL('./', import.meta.url);
const source = JSON.parse(fs.readFileSync(new URL('catalog.snapshot.json', routerRoot)));
const providers = new Set(['groq-cloud', 'cohere', 'openrouter']);
const additionalModels = new Map([
  ['google-ai-studio', 'gemini-3.1-flash-lite', process.env.GEMINI_API_KEY],
  ['cloudflare-workers-ai', '@cf/openai/gpt-oss-120b',
    process.env.CLOUDFLARE_ACCOUNT_ID && process.env.CLOUDFLARE_API_TOKEN],
  ['requesty', 'nvidia/nemotron-3.5-lightning-30b-a3b', process.env.REQUESTY_API_KEY],
  ['vercel-ai-gateway', 'nvidia/nemotron-3.5-lightning-free', process.env.VERCEL_AI_GATEWAY_API_KEY],
].filter(([, , credential]) => credential?.trim()).map(([slug, model]) => [slug, model]));
for (const [slug, model] of additionalModels) {
  if (!source.providers.some(provider => provider.slug === slug && provider.models.some(item => item.id === model))) {
    throw new Error(`Modelo autorizado ausente no catálogo: ${slug}/${model}`);
  }
  providers.add(slug);
}
source.providers = source.providers.filter(provider => providers.has(provider.slug)).map(provider => ({
  ...provider,
  anonymous_key: null,
  models: provider.slug === 'openrouter'
    ? provider.models.filter(model => model.id.endsWith(':free'))
    : provider.models.filter(model => !additionalModels.has(provider.slug) || model.id === additionalModels.get(provider.slug)),
}));
fs.mkdirSync(home, { recursive: true, mode: 0o700 });
const catalog = JSON.stringify(source);
fs.writeFileSync(path.join(home, 'catalog.json'), catalog);
const catalogServer = http.createServer((_, response) => {
  response.writeHead(200, { 'content-type': 'application/json' });
  response.end(catalog);
});
await new Promise(resolve => catalogServer.listen(0, '127.0.0.1', resolve));

const configPath = path.join(home, 'config.json');
const saved = fs.existsSync(configPath) ? JSON.parse(fs.readFileSync(configPath)) : {};
// Reimport provider credentials from the environment instead of reusing old keys.
if (process.env.DITADO_ROUTER_ENV_ONLY === 'true') delete saved.providers;
const config = {
  ...saved,
  host: '0.0.0.0',
  port: 4000,
  strategy: 'order',
  chain: [
    'groq-cloud/openai/gpt-oss-120b',
    'cohere/command-a-plus-05-2026',
    'openrouter/particle-ai/particle-1:free',
    ...Array.from(additionalModels, ([slug, model]) => `${slug}/${model}`),
  ],
  sticky_minutes: 0,
  max_attempts: Math.max(5, 3 + additionalModels.size),
  request_timeout_s: 55,
  first_token_timeout_s: 18,
  catalog: { url: `http://127.0.0.1:${catalogServer.address().port}/catalog.json`, refresh_hours: 24 },
  cache: { enabled: false },
  ollama: { enabled: false },
  mcp: { enabled: false },
  log_requests: false,
};
delete config.api_key;
fs.writeFileSync(configPath, JSON.stringify(config), { mode: 0o600 });
const { startServer } = await import(new URL('src/server.js', routerRoot));
await startServer({ quiet: true });
