# Plano de Implementação: Verificação de Integração

## Visão Geral

Este plano de implementação foca em validar e garantir a integração completa entre os três componentes do ecossistema IoT. As tarefas são organizadas para validar configuração, autenticação, fluxos de comunicação, tratamento de erros e logging.

O plano assume que os três componentes já estão implementados individualmente e foca em verificar e corrigir problemas de integração.

## Tarefas

- [x] 1. Validar e Corrigir Configuração de URLs
  - Verificar que todas as URLs de comunicação estão configuradas corretamente
  - Corrigir configurações se necessário
  - _Requisitos: 1.1, 1.2, 1.3, 1.4_

- [x] 1.1 Verificar configuração do Frontend
  - Abrir `web-iot-management/src/environments/environment.ts`
  - Verificar que `apiUrl` está configurado como `http://localhost:5045/api`
  - Corrigir se necessário
  - _Requisitos: 1.1_

- [x] 1.2 Verificar configuração do Backend C#
  - Abrir `api-business-rules/Api/appsettings.json`
  - Verificar que `ExternalServices.PythonAgent.BaseUrl` está configurado como `http://localhost:8000`
  - Verificar que `ExternalServices.CIoTD_API.BaseUrl` está configurado corretamente
  - Corrigir se necessário
  - _Requisitos: 1.2, 1.3_

- [x] 1.2.1 Corrigir Docker Networking para Backend C#
  - Corrigir variável de ambiente no `docker-compose.yml`
  - Alterar de `PythonApiUrl` para `ExternalServices__PythonAgent__BaseUrl`
  - Usar nome do container `python-api:8000` ao invés de `localhost:8000`
  - Validar que ASP.NET Core sobrescreve appsettings.json corretamente
  - _Requisitos: 1.2, 2.1_

- [ ]* 1.3 Escrever teste de propriedade para prefixo /api
  - **Propriedade 1: URL Prefix Consistency**
  - **Valida: Requisitos 1.4**
  - Criar teste em `web-iot-management/src/app/features/devices/services/device.service.spec.ts`
  - Usar fast-check para gerar device IDs aleatórios
  - Verificar que todas as URLs construídas contêm `/api/device`
  - Configurar para 100 iterações

- [x] 2. Validar e Corrigir Autenticação End-to-End
  - Verificar que autenticação Basic Auth funciona corretamente
  - Testar fluxo completo de login
  - _Requisitos: 2.1, 2.2, 2.3, 2.4, 2.5, 2.6_

- [x] 2.1 Verificar implementação de Basic Auth no Frontend
  - Abrir `web-iot-management/src/app/core/services/auth.service.ts`
  - Verificar que credenciais são codificadas em Base64
  - Verificar que header `Authorization: Basic <token>` é incluído em todas as requisições
  - _Requisitos: 2.2, 2.3_

- [x] 2.2 Verificar implementação de Basic Auth no Backend C#
  - Abrir `api-business-rules/Api/Authentication/BasicAuthenticationHandler.cs`
  - Verificar que requisições sem auth retornam 401
  - Verificar que requisições com credenciais inválidas retornam 401
  - Verificar que requisições com credenciais válidas (admin:admin123) são processadas
  - _Requisitos: 2.4, 2.5, 2.6_

- [ ]* 2.3 Escrever teste de propriedade para encoding Base64
  - **Propriedade 2: Base64 Encoding Correctness**
  - **Valida: Requisitos 2.2**
  - Criar teste em `web-iot-management/src/app/core/services/auth.service.spec.ts`
  - Usar fast-check para gerar pares username/password aleatórios
  - Verificar que encode → decode retorna valores originais
  - Configurar para 100 iterações

- [ ]* 2.4 Escrever teste de propriedade para Authorization header
  - **Propriedade 3: Authorization Header Presence**
  - **Valida: Requisitos 2.3**
  - Criar teste em `web-iot-management/src/app/features/devices/services/device.service.spec.ts`
  - Usar fast-check para gerar requisições aleatórias
  - Verificar que todas incluem header `Authorization: Basic <token>`
  - Configurar para 100 iterações

- [ ]* 2.5 Escrever teste de propriedade para rejeição de credenciais inválidas
  - **Propriedade 4: Invalid Credentials Rejection**
  - **Valida: Requisitos 2.5**
  - Criar teste em `api-business-rules/Unit.Test/Api/Authentication/BasicAuthenticationHandlerTest.cs`
  - Usar FsCheck para gerar credenciais inválidas aleatórias
  - Verificar que todas retornam HTTP 401
  - Configurar para 100 iterações

- [x] 3. Validar Fluxo de Listagem de Dispositivos
  - Testar comunicação Frontend → Backend C# → CIoTD API
  - Verificar tratamento de erros
  - _Requisitos: 3.1, 3.2, 3.3, 3.4, 3.5, 3.6_

- [x] 3.1 Testar listagem de dispositivos (happy path)
  - Iniciar os três componentes (Frontend, Backend C#, CIoTD API mock)
  - Fazer login no Frontend
  - Navegar para página de dispositivos
  - Verificar que lista de identificadores é exibida
  - _Requisitos: 3.1, 3.2, 3.4_

- [ ]* 3.2 Escrever teste de propriedade para Result<T> pattern em sucesso
  - **Propriedade 5: Result Pattern for Success**
  - **Valida: Requisitos 3.3, 4.3, 5.11**
  - Criar teste em `api-business-rules/Unit.Test/Core/DeviceIot/DeviceServiceTest.cs`
  - Usar FsCheck para gerar device IDs aleatórios
  - Verificar que respostas bem-sucedidas têm `isSuccess=true`, `value` populado, `errors` vazio
  - Configurar para 100 iterações

- [x] 3.3 Testar tratamento de erro de rede
  - Parar CIoTD API mock
  - Tentar listar dispositivos no Frontend
  - Verificar que erro NETWORK_ERROR é retornado e exibido
  - _Requisitos: 3.5_

- [x] 3.4 Testar tratamento de timeout
  - Configurar CIoTD API mock para responder lentamente (> 30s)
  - Tentar listar dispositivos no Frontend
  - Verificar que erro TIMEOUT é retornado e exibido
  - _Requisitos: 3.6_

- [x] 4. Validar Fluxo de Detalhes de Dispositivo
  - Testar comunicação Frontend → Backend C# → CIoTD API
  - Verificar exibição de detalhes completos
  - _Requisitos: 4.1, 4.2, 4.3, 4.4, 4.5, 4.6_

- [x] 4.1 Testar detalhes de dispositivo (happy path)
  - Clicar em um dispositivo na lista
  - Verificar que detalhes são exibidos (identifier, description, manufacturer, url, commands)
  - _Requisitos: 4.1, 4.2, 4.4_

- [ ]* 4.2 Escrever teste de propriedade para completude de exibição
  - **Propriedade 6: Device Display Completeness**
  - **Valida: Requisitos 4.4**
  - Criar teste em `web-iot-management/src/app/features/devices/device-detail/device-detail.component.spec.ts`
  - Usar fast-check para gerar objetos Device aleatórios
  - Verificar que todos os campos obrigatórios são renderizados
  - Configurar para 100 iterações

- [x] 4.3 Testar dispositivo não encontrado
  - Tentar acessar dispositivo inexistente (ex: device-999)
  - Verificar que erro DEVICE_NOT_FOUND é retornado e exibido
  - _Requisitos: 4.5, 4.6_

- [x] 5. Validar Fluxo de Execução de Comando
  - Testar comunicação completa Frontend → Backend C# → Python Agent → Device
  - Verificar validações e protocolo TCP/Telnet
  - _Requisitos: 5.1, 5.2, 5.3, 5.4, 5.5, 5.6, 5.7, 5.8, 5.9, 5.10, 5.11, 5.12_

- [x] 5.1 Verificar geração dinâmica de formulário
  - Selecionar comando com parâmetros
  - Verificar que campos de input são gerados dinamicamente
  - Verificar que número de campos = número de parâmetros
  - _Requisitos: 5.1_

- [ ]* 5.2 Escrever teste de propriedade para geração dinâmica de formulário
  - **Propriedade 7: Dynamic Form Generation**
  - **Valida: Requisitos 5.1**
  - Criar teste em `web-iot-management/src/app/features/devices/command-form/command-form.component.spec.ts`
  - Usar fast-check para gerar comandos com número variável de parâmetros
  - Verificar que número de campos = número de parâmetros
  - Configurar para 100 iterações

- [x] 5.2 Verificar validação de comando no Backend C#
  - Abrir `api-business-rules/Core/DeviceIot/Services/DeviceService.cs`
  - Verificar que método `ExecuteCommandAsync` valida comando existe no schema
  - Verificar que retorna COMMAND_NOT_FOUND se comando não existe
  - _Requisitos: 5.3, 5.4_

- [ ]* 5.3 Escrever teste de propriedade para validação de comando
  - **Propriedade 8: Command Validation Against Schema**
  - **Valida: Requisitos 5.3**
  - Criar teste em `api-business-rules/Unit.Test/Core/DeviceIot/DeviceServiceTest.cs`
  - Usar FsCheck para gerar comandos aleatórios
  - Verificar que validação sempre verifica contra schema do dispositivo
  - Configurar para 100 iterações

- [x] 5.4 Verificar validação de parâmetros no Backend C#
  - Verificar que método `ExecuteCommandAsync` valida parâmetros obrigatórios
  - Verificar que retorna MISSING_PARAMETERS se parâmetros faltando
  - _Requisitos: 5.5, 5.6_

- [ ]* 5.5 Escrever teste de propriedade para validação de parâmetros
  - **Propriedade 9: Required Parameters Validation**
  - **Valida: Requisitos 5.5**
  - Criar teste em `api-business-rules/Unit.Test/Core/DeviceIot/DeviceServiceTest.cs`
  - Usar FsCheck para gerar comandos com parâmetros obrigatórios
  - Verificar que validação sempre verifica todos os parâmetros obrigatórios
  - Configurar para 100 iterações

- [x] 5.6 Verificar formatação de comando TCP no Python Agent
  - Abrir `api-iot-command/app/services/device_service.py`
  - Verificar que método `execute_command` formata comando como `{command} {param1} {param2}\r`
  - Verificar que terminador `\r` é sempre incluído
  - _Requisitos: 5.8, 5.9, 8.1, 8.2_

- [ ]* 5.7 Escrever teste de propriedade para formatação de comando TCP
  - **Propriedade 10: TCP Command Format Consistency**
  - **Valida: Requisitos 5.8, 8.1**
  - Criar teste em `api-iot-command/tests/property/test_command_format_properties.py`
  - Usar Hypothesis para gerar comandos e parâmetros aleatórios
  - Verificar formato `{command} {param1} {param2} ... {paramN}\r`
  - Configurar para 100 iterações

- [ ]* 5.8 Escrever teste de propriedade para terminador \r
  - **Propriedade 11: Carriage Return Terminator Presence**
  - **Valida: Requisitos 5.9, 8.2**
  - Criar teste em `api-iot-command/tests/property/test_command_format_properties.py`
  - Usar Hypothesis para gerar comandos aleatórios
  - Verificar que todos terminam com `\r`
  - Configurar para 100 iterações

- [x] 5.9 Verificar remoção de terminador \r na resposta
  - Abrir `api-iot-command/app/services/device_service.py`
  - Verificar que método `execute_command` remove `\r` da resposta do dispositivo
  - _Requisitos: 8.4, 8.5_

- [ ]* 5.10 Escrever teste de propriedade para remoção de terminador
  - **Propriedade 12: Response Terminator Removal**
  - **Valida: Requisitos 8.5**
  - Criar teste em `api-iot-command/tests/property/test_response_format_properties.py`
  - Usar Hypothesis para gerar respostas com `\r`
  - Verificar que `\r` é sempre removido
  - Configurar para 100 iterações

- [x] 5.11 Testar execução de comando (happy path)
  - Iniciar Python Agent em modo mock (USE_MOCK=true)
  - Selecionar comando e preencher parâmetros
  - Executar comando
  - Verificar que resposta é exibida corretamente
  - _Requisitos: 5.2, 5.7, 5.10, 5.11, 5.12_

- [x] 5.12 Testar comando inexistente
  - Tentar executar comando que não existe no schema
  - Verificar que erro COMMAND_NOT_FOUND é retornado e exibido
  - _Requisitos: 7.1, 7.4_

- [x] 5.13 Testar parâmetros faltando
  - Tentar executar comando sem fornecer parâmetros obrigatórios
  - Verificar que erro MISSING_PARAMETERS é retornado e exibido
  - _Requisitos: 7.2, 7.4_

- [x] 6. Validar Tratamento de Erros de Rede
  - Testar timeouts e falhas de conexão em todos os pontos de integração
  - _Requisitos: 6.1, 6.2, 6.3, 6.4, 6.5, 6.6, 6.7_

- [x] 6.1 Testar timeout Backend C# → CIoTD API
  - Configurar CIoTD API mock para responder lentamente
  - Tentar listar dispositivos
  - Verificar que erro TIMEOUT é retornado
  - _Requisitos: 6.1_

- [x] 6.2 Testar timeout Backend C# → Python Agent
  - Configurar Python Agent para responder lentamente
  - Tentar executar comando
  - Verificar que erro TIMEOUT é retornado
  - _Requisitos: 6.2_

- [x] 6.3 Testar timeout Python Agent → Device
  - Configurar Python Agent em modo real (USE_MOCK=false)
  - Tentar conectar a dispositivo inexistente
  - Verificar que erro DEVICE_TIMEOUT é retornado
  - _Requisitos: 6.3_

- [x] 6.4 Testar erro de conexão Backend C# → CIoTD API
  - Parar CIoTD API mock
  - Tentar listar dispositivos
  - Verificar que erro NETWORK_ERROR é retornado
  - _Requisitos: 6.4_

- [x] 6.5 Testar erro de conexão Backend C# → Python Agent
  - Parar Python Agent
  - Tentar executar comando
  - Verificar que erro NETWORK_ERROR é retornado
  - _Requisitos: 6.5_

- [x] 6.6 Testar erro de conexão Python Agent → Device
  - Configurar Python Agent em modo real (USE_MOCK=false)
  - Tentar conectar a dispositivo com porta fechada
  - Verificar que erro CONNECTION_FAILED é retornado
  - _Requisitos: 6.6_

- [x] 7. Validar Resiliência e Retry
  - Verificar que Polly está configurado corretamente no Backend C#
  - Testar retry automático em falhas transitórias
  - _Requisitos: 10.1, 10.2, 10.3, 10.4, 10.5_

- [x] 7.1 Verificar configuração do Polly
  - Abrir `api-business-rules/Infrastructure/DependencyInjection.cs`
  - Verificar que HttpClient está configurado com Polly
  - Verificar que retry count = 3
  - Verificar que backoff é exponencial (2s, 4s, 8s)
  - _Requisitos: 10.1, 10.2, 10.4_

- [x] 7.2 Testar retry automático
  - Configurar CIoTD API mock para falhar 2 vezes e depois suceder
  - Tentar listar dispositivos
  - Verificar que requisição é bem-sucedida após retries
  - _Requisitos: 10.2_

- [x] 7.3 Testar falha após 3 tentativas
  - Configurar CIoTD API mock para sempre falhar
  - Tentar listar dispositivos
  - Verificar que erro é retornado após 3 tentativas
  - _Requisitos: 10.3_

- [x] 7.4 Verificar que Python Agent não faz retry
  - Abrir `api-iot-command/app/services/device_service.py`
  - Verificar que não há lógica de retry em `execute_command`
  - _Requisitos: 10.5_

- [x] 8. Validar Logging e Observabilidade
  - Verificar que logs estruturados estão sendo gerados corretamente
  - Validar que logs contêm informações necessárias
  - _Requisitos: 11.1, 11.2, 11.3, 11.4, 11.5, 11.6_

- [ ]* 8.1 Escrever teste de propriedade para logging do Frontend
  - **Propriedade 13: Frontend Request Logging Completeness**
  - **Valida: Requisitos 11.1**
  - Criar teste em `web-iot-management/src/app/features/devices/services/device.service.spec.ts`
  - Usar fast-check para gerar requisições aleatórias
  - Verificar que logs contêm método, URL e device_id
  - Configurar para 100 iterações

- [ ]* 8.2 Escrever teste de propriedade para logging do Backend C#
  - **Propriedade 14: Backend Request Logging Completeness**
  - **Valida: Requisitos 11.2**
  - Criar teste em `api-business-rules/Unit.Test/Core/DeviceIot/DeviceServiceTest.cs`
  - Usar FsCheck para gerar requisições aleatórias
  - Verificar que logs contêm device_id, command e parameters
  - Configurar para 100 iterações

- [ ]* 8.3 Escrever teste de propriedade para logging de chamadas externas
  - **Propriedade 15: Backend External Call Logging Completeness**
  - **Valida: Requisitos 11.3**
  - Criar teste em `api-business-rules/Unit.Test/Infrastructure/DeviceIot/Integrations/CIoTDApiClientTest.cs`
  - Usar FsCheck para gerar chamadas aleatórias
  - Verificar que logs contêm URL, timeout e resultado
  - Configurar para 100 iterações

- [ ]* 8.4 Escrever teste de propriedade para logging do Python Agent
  - **Propriedade 16: Python Agent Request Logging Completeness**
  - **Valida: Requisitos 11.4**
  - Criar teste em `api-iot-command/tests/property/test_logging_properties.py`
  - Usar Hypothesis para gerar requisições aleatórias
  - Verificar que logs contêm device_id, command, host e port
  - Configurar para 100 iterações

- [ ]* 8.5 Escrever teste de propriedade para logging de execução TCP
  - **Propriedade 17: Python Agent Execution Logging Completeness**
  - **Valida: Requisitos 11.5**
  - Criar teste em `api-iot-command/tests/property/test_logging_properties.py`
  - Usar Hypothesis para gerar comandos aleatórios
  - Verificar que logs contêm comando formatado e tempo de execução
  - Configurar para 100 iterações

- [ ]* 8.6 Escrever teste de propriedade para logging de erros
  - **Propriedade 18: Error Logging Completeness**
  - **Valida: Requisitos 11.6**
  - Criar testes em todos os três componentes
  - Usar geradores para simular erros aleatórios
  - Verificar que logs contêm stack trace e contexto
  - Configurar para 100 iterações

- [x] 9. Validar Modo Mock
  - Verificar que Python Agent funciona corretamente em modo mock
  - Testar integração end-to-end com mock
  - _Requisitos: 12.1, 12.2, 12.3, 12.4, 12.5_

- [x] 9.1 Testar Python Agent em modo mock
  - Configurar USE_MOCK=true no Python Agent
  - Executar comando via Backend C#
  - Verificar que resposta simulada é retornada
  - Verificar que delay está entre 100-500ms
  - Verificar que nenhuma conexão TCP real é feita
  - _Requisitos: 12.1, 12.2, 12.3_

- [x] 9.2 Testar integração end-to-end com mock
  - Iniciar todos os componentes com Python Agent em modo mock
  - Fazer login no Frontend
  - Listar dispositivos
  - Ver detalhes de dispositivo
  - Executar comando
  - Verificar que tudo funciona normalmente
  - _Requisitos: 12.4, 12.5_

- [x] 10. Checkpoint Final - Validação Completa
  - Executar todos os testes
  - Verificar que integração end-to-end funciona
  - Documentar problemas encontrados e soluções aplicadas

- [x] 10.1 Executar todos os testes unitários
  - Frontend: `npm test` em web-iot-management
  - Backend C#: `dotnet test` em api-business-rules
  - Python Agent: `pytest` em api-iot-command
  - Verificar que todos os testes passam

- [x] 10.2 Executar testes de integração end-to-end
  - Iniciar todos os componentes
  - Executar suite de testes de integração
  - Verificar que todos os fluxos funcionam corretamente

- [x] 10.3 Documentar resultados
  - Criar documento com problemas encontrados
  - Documentar soluções aplicadas
  - Atualizar README.md de cada componente se necessário

## Notas

- Tarefas marcadas com `*` são opcionais (testes de propriedade) e podem ser puladas para MVP mais rápido
- Cada tarefa referencia requisitos específicos para rastreabilidade
- Checkpoints garantem validação incremental
- Testes de propriedade validam corretude universal
- Testes unitários validam exemplos específicos e casos extremos
- Configurar para 100 iterações mínimas em todos os testes de propriedade
