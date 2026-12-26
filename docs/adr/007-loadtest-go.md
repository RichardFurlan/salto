# ADR-007: Teste de carga em Go

**Data:** 2026-12-05

## Contexto
O README sugere Rust, mas a pessoa mantenedora tem mais familiaridade com Go. A ferramenta precisa medir taxa de chegada, latência real, percentis e hot key.

## Decisão
Implementar o gerador em Go usando apenas a biblioteca padrão. A CLI aceita `--base-url`, `--codes`, `--rate`, `--duration`, `--concurrency`, `--distribution` e `--hot-code`.

## Consequências
- Uma dependência de toolchain a menos para o estudo.
- O gerador não segue redirects e mede a latência desde o horário previsto de envio.
- O README original é mantido como referência de requisitos; a implementação fica em `loadtest/`.

## Evidência
`loadtest/cmd/loadtest/main.go`.
