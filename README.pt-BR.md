[English](README.md) · **Português (Brasil)**

# TerraScope IoT

**Agricultura de precisão · Gerenciamento de dispositivos**

Explore uma estufa, um sensor de solo, uma estação meteorológica e uma válvula de irrigação pelo portal em inglês. Um quinto sensor fica indisponível de propósito para demonstrar o tratamento de falhas. Todos os dispositivos e todas as leituras são simulados.

![Inventário com quatro dispositivos disponíveis e um indisponível](docs/portfolio/01-dashboard.png)

## Execução local

Instale o Docker com Compose v2 ou superior, um shell POSIX e o OpenSSL. A primeira compilação baixa as imagens e os pacotes. Na raiz do repositório, execute o script de configuração uma vez. Ele cria um arquivo `.env` privado, ignorado pelo Git, e preserva qualquer arquivo existente.

```sh
./scripts/setup.sh
docker compose config --quiet
docker compose up --build -d --wait
docker compose ps
```

Abra [o portal](http://127.0.0.1:4200) e use `DEMO_USER` e `DEMO_PASSWORD` do `.env` da raiz. Mantenha `JWT_KEY` em sigilo. Se a porta estiver ocupada, defina `PORTAL_PORT=14200` nesse arquivo antes de iniciar e abra a [porta 14200](http://127.0.0.1:14200). O arquivo de exemplo documenta os nomes das variáveis.

Selecione **Greenhouse A — Temperature Sensor**, escolha **Celsius** e pressione **Run command**. O resultado mostra 24,5 °C, o horário UTC, os parâmetros usados e a duração. Expanda **Technical response** para ver a resposta completa. Experimente configurar 121 minutos de irrigação para conferir a validação do intervalo.

| Configuração do comando | Leitura |
|---|---|
| ![Comando de temperatura](docs/portfolio/02-device-details.png) | ![Leitura simulada](docs/portfolio/03-command-result.png) |

[Ver o inventário no celular](docs/portfolio/04-mobile.png)

## Arquitetura

```mermaid
flowchart LR
  Navegador -->|loopback| Portal[Angular 22 + Nginx]
  Portal -->|/api · JWT Bearer| API[.NET 10 Minimal APIs]
  API -->|HTTP interno| Agente[Python 3.14 + FastAPI]
  Agente --> Simulador[Simulador em memória]
```

Somente o Nginx publica uma porta. O servidor de desenvolvimento Angular usa um proxy equivalente para a porta 5045. A interface utiliza TypeScript 6, RxJS 7.8, Tailwind 4, fontes locais e ícones Lucide. A camada Core valida os comandos, o adaptador HTTP traduz a resposta do agente e o Pydantic valida os tipos recebidos. Consulte o [desenho da API](docs/sdd/design.md) e os [requisitos](docs/sdd/requirements.md).

## Reinicialização offline

Preserve as imagens compiladas. A reinicialização restaura o estado inicial do simulador.

```sh
docker compose down
docker compose up --no-build --pull never -d --wait
```

## Verificação

Para testar o código, instale o SDK .NET 10.0.404, uv, curl e Node 24.16.0. Deixe livres as portas locais 8000 e 9999 para os testes de backend. Mantenha a demonstração ativa para o Playwright. Instale as dependências e o Chromium uma vez com acesso à internet.

```sh
(cd api-iot-command && uv venv --python 3.14 .venv314 && uv pip sync --python .venv314 requirements-dev.txt)
(cd web-iot-management && npm ci && npx playwright install chromium)
(cd api-iot-command && USE_MOCK=true .venv314/bin/pytest)
./scripts/test-backend.sh
(cd web-iot-management && npm run build && npm test -- --watch=false && npm run e2e)
```

Use `CAPTURE=1 npm run e2e` na pasta do portal para atualizar as quatro imagens. No Linux nativo, `./scripts/test-offline.sh` recria os serviços em redes internas, testa pelo endereço do contêiner na rede bridge e restaura a porta habitual. O procedimento interrompe as sessões locais. [Resultados e auditorias](docs/validation/final-report.md) · [Revisão humana](docs/sdd/validation.md)

## Segurança e limites

A demonstração usa HTTP local e uma conta. O token expira em uma hora. Sair apaga os dados da sessão na aba. Evite registrar segredos e a configuração expandida do Compose. Troque credenciais históricas usadas em outros ambientes. O catálogo é somente leitura. As rotas de escrita permanecem por compatibilidade. O estado da válvula é compartilhado em memória. Os comandos de temporização e calibração confirmam os parâmetros sem agendar ações físicas. Não há histórico de telemetria. O TCP permanece isolado da demonstração e os destinos enviados pelo cliente são ignorados. Encerre com `docker compose down`.
