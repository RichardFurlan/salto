export default defineNuxtConfig({
  compatibilityDate: "2026-05-08",
  devtools: { enabled: false },
  ssr: false,
  app: {
    head: {
      title: "Salto",
      htmlAttrs: { lang: "pt-BR" },
      meta: [
        { name: "description", content: "Salto encurta links com processamento assíncrono e atualização em tempo real." }
      ],
      link: [
        { rel: "preconnect", href: "https://fonts.googleapis.com" },
        { rel: "preconnect", href: "https://fonts.gstatic.com", crossorigin: "" },
        {
          rel: "stylesheet",
          href: "https://fonts.googleapis.com/css2?family=DM+Sans:opsz,wght@9..40,400;9..40,500;9..40,600;9..40,700&family=Fraunces:opsz,wght@9..144,500;9..144,600&family=JetBrains+Mono:wght@400;500&display=swap"
        }
      ]
    }
  },
  css: ["~/assets/css/main.css"],
  components: [
    {
      path: "~/components",
      pathPrefix: false
    }
  ],
  nitro: {
    preset: "static"
  }
});
