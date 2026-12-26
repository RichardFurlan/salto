# ADR-008: Front em Nuxt 3 estático

**Data:** 2026-12-05

## Contexto
O front precisa ser simples de servir atrás do Nginx e consumir a API no mesmo domínio.

## Decisão
Usar Nuxt 3 com `ssr: false` e `nuxt generate`. O Nginx serve o diretório `.output/public` e faz proxy de `/api/*`, `/{code}` e `/swagger`.

## Consequências
- O front é apenas HTML/CSS/JS estático, sem processo Node em produção.
- As chamadas à API usam caminhos relativos, evitando configuração de CORS.
- A página é renderizada no navegador; SEO não é objetivo neste projeto.

## Evidência
`frontend/nuxt.config.ts`, `infra/nginx/default.conf`, `infra/nginx/Dockerfile`.
