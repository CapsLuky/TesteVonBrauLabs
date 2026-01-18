# Plano de Implementação: Frontend de Gerenciamento de Dispositivos IoT

## Visão Geral

Este plano de implementação detalha as tarefas necessárias para construir a aplicação Angular 20 de gerenciamento de dispositivos IoT. As tarefas seguem uma abordagem incremental, construindo funcionalidades core primeiro e adicionando features progressivamente. Cada tarefa referencia requisitos específicos e inclui sub-tarefas opcionais para testes.

## Tarefas

- [x] 0. Configurar Tailwind CSS
  - Instalar tailwindcss, postcss, autoprefixer
  - Instalar @tailwindcss/forms plugin
  - Criar tailwind.config.js com tema claro personalizado
  - Configurar src/styles.scss com @tailwind directives
  - Adicionar fonte Inter do Google Fonts
  - Criar classes utilitárias customizadas (btn, card, input, badge)
  - _Requisitos: 7.1, 7.2, 7.3, 7.4, 10.7, 10.8_

- [x] 1. Configurar estrutura do projeto e modelos de dados
  - Criar estrutura de diretórios (core/, features/, shared/)
  - Definir interfaces TypeScript para ApiResponse, Device, Command, CommandExecution
  - Configurar environment files com URL da API e credenciais
  - Configurar app.config.ts com provideHttpClient e provideRouter
  - _Requisitos: 9.1, 9.2, 9.3, 10.1, 10.9_

- [ ]* 1.1 Escrever testes unitários para modelos de dados
  - Testar estrutura de interfaces TypeScript
  - Validar tipos com tsc --noEmit
  - _Requisitos: 10.1_

- [x] 2. Implementar serviço de autenticação (AuthService)
  - [x] 2.1 Criar AuthService com signals para isAuthenticated e currentUser
    - Implementar método login() que valida credenciais admin/admin123
    - Implementar método logout() que limpa estado
    - Implementar método getAuthHeader() que retorna Basic Auth header
    - Persistir estado em sessionStorage
    - _Requisitos: 1.2, 1.3, 1.4, 1.6, 8.1, 8.2, 10.3, 10.11_
  
  - [ ]* 2.2 Escrever teste de propriedade para autenticação com credenciais válidas
    - **Propriedade 1: Autenticação com Credenciais Válidas**
    - **Valida: Requisitos 1.2**
  
  - [ ]* 2.3 Escrever teste de propriedade para rejeição de credenciais inválidas
    - **Propriedade 2: Rejeição de Credenciais Inválidas**
    - **Valida: Requisitos 1.3**
  
  - [ ]* 2.4 Escrever teste de propriedade para persistência de estado
    - **Propriedade 3: Persistência de Estado de Autenticação**
    - **Valida: Requisitos 1.4**
  
  - [ ]* 2.5 Escrever teste de propriedade para limpeza de estado no logout
    - **Propriedade 5: Limpeza de Estado no Logout**
    - **Valida: Requisitos 1.6**

- [x] 3. Implementar guard de autenticação e interceptor HTTP
  - [x] 3.1 Criar AuthGuard como CanActivateFn
    - Verificar isAuthenticated signal
    - Redirecionar para /login se não autenticado
    - Preservar URL original para redirect após login
    - _Requisitos: 1.5, 10.3_
  
  - [x] 3.2 Criar AuthInterceptor como HttpInterceptorFn
    - Adicionar header Authorization com Basic Auth
    - Adicionar header Content-Type: application/json
    - Interceptar erros 401, 404, 500 e network errors
    - Redirecionar para login em caso de 401
    - _Requisitos: 6.1, 6.2, 6.3, 6.4, 9.1, 9.2, 9.5_
  
  - [ ]* 3.3 Escrever teste de propriedade para proteção de rotas
    - **Propriedade 4: Proteção de Rotas**
    - **Valida: Requisitos 1.5**
  
  - [ ]* 3.4 Escrever testes unitários para interceptor
    - Testar adição de headers
    - Testar tratamento de cada tipo de erro HTTP
    - _Requisitos: 6.1, 6.2, 6.3, 6.4_
  
  - [ ]* 3.5 Escrever teste de propriedade para headers HTTP corretos
    - **Propriedade 19: Headers HTTP Corretos**
    - **Valida: Requisitos 9.1, 9.2**

- [x] 4. Implementar serviço de notificações (NotificationService)
  - [x] 4.1 Criar NotificationService com signal para array de notificações
    - Implementar métodos success(), error(), info()
    - Implementar auto-remoção após 5 segundos
    - Limitar máximo de 3 notificações simultâneas
    - Gerar IDs únicos para cada notificação
    - _Requisitos: 6.5, 6.7, 8.1, 8.2, 10.3, 10.11_
  
  - [ ]* 4.2 Escrever teste de propriedade para sistema de notificações
    - **Propriedade 15: Sistema de Notificações Consistente**
    - **Valida: Requisitos 5.3, 5.4, 6.5**
  
  - [ ]* 4.3 Escrever teste de propriedade para gerenciamento de múltiplas notificações
    - **Propriedade 16: Gerenciamento de Múltiplas Notificações**
    - **Valida: Requisitos 6.7**

- [x] 5. Implementar componente de notificação toast
  - Criar NotificationToastComponent standalone
  - Usar signal do NotificationService para exibir notificações
  - Implementar animações de entrada/saída com Tailwind (fade-in)
  - Adicionar botão de fechar manual com classe touch-target
  - Usar classes Tailwind: bg-success-50, bg-error-50, border-l-4, rounded-lg, shadow-card
  - Aplicar estilos responsivos (fixed top-4 right-4)
  - _Requisitos: 6.5, 6.7, 7.4, 10.1, 10.2, 10.4, 10.5, 10.6_

- [x] 6. Implementar componentes de loading e erro
  - Criar LoadingSpinnerComponent standalone com animação Tailwind (animate-spin)
  - Criar ErrorMessageComponent standalone com input para mensagem e output para retry
  - Usar classes Tailwind: card, btn-primary, text-error-600
  - Aplicar ChangeDetectionStrategy.OnPush
  - _Requisitos: 2.2, 2.3, 3.2, 3.3, 10.1, 10.2, 10.4_

- [x] 7. Checkpoint - Verificar infraestrutura base
  - Garantir que todos os testes passam, perguntar ao usuário se há dúvidas.

- [x] 8. Implementar serviço de dispositivos (DeviceService)
  - [x] 8.1 Criar DeviceService com métodos HTTP
    - Implementar getDevices(): Observable<ApiResponse<DeviceList>>
    - Implementar getDeviceById(id): Observable<ApiResponse<Device>>
    - Implementar executeCommand(deviceId, request): Observable<ApiResponse<CommandExecutionResult>>
    - Usar inject() para HttpClient
    - Configurar base URL da API
    - _Requisitos: 2.1, 3.1, 5.1, 9.1, 9.2, 9.3, 10.3, 10.9, 10.12_
  
  - [ ]* 8.2 Escrever testes unitários para DeviceService
    - Mockar HttpClient
    - Testar cada método com respostas de sucesso e erro
    - Verificar URLs e headers corretos
    - _Requisitos: 9.1, 9.2, 9.3_
  
  - [ ]* 8.3 Escrever teste de propriedade para parsing de ApiResponse
    - **Propriedade 20: Parsing de ApiResponse**
    - **Valida: Requisitos 9.3**
  
  - [ ]* 8.4 Escrever teste de propriedade para extração de mensagens de erro
    - **Propriedade 21: Extração de Mensagens de Erro**
    - **Valida: Requisitos 9.4**
  
  - [ ]* 8.5 Escrever teste de propriedade para tratamento de falhas HTTP
    - **Propriedade 22: Tratamento Gracioso de Falhas HTTP**
    - **Valida: Requisitos 9.5**

- [x] 9. Implementar componente de login (LoginComponent)
  - [x] 9.1 Criar LoginComponent standalone
    - Criar signals para username, password, isLoading, errorMessage
    - Criar computed signal isFormValid
    - Criar FormGroup reativo com validações required
    - Implementar método onSubmit() que chama AuthService.login()
    - Redirecionar para /devices em caso de sucesso
    - Exibir erro via signal errorMessage
    - Aplicar ChangeDetectionStrategy.OnPush
    - Usar controle de fluxo nativo (@if) para exibir erros e loading
    - Usar classes Tailwind: card, input, label, btn-primary, text-error-600
    - Centralizar card com max-w-md mx-auto
    - _Requisitos: 1.1, 1.2, 1.3, 8.1, 8.2, 10.1, 10.2, 10.3, 10.4, 10.5, 10.6, 10.7, 10.10, 10.11, 10.12_
  
  - [ ]* 9.2 Escrever testes unitários para LoginComponent
    - Testar renderização do formulário
    - Testar validação de campos
    - Testar submissão com credenciais válidas e inválidas
    - _Requisitos: 1.1, 1.2, 1.3_

- [x] 10. Implementar componente de lista de dispositivos (DeviceListComponent)
  - [x] 10.1 Criar DeviceListComponent standalone
    - Criar signals para devices, isLoading, errorMessage
    - Criar computed signal hasDevices
    - Implementar método loadDevices() que chama DeviceService.getDevices()
    - Usar toSignal() para converter Observable em Signal
    - Implementar método onDeviceClick(deviceId) que navega para /devices/:id
    - Implementar método onRetry() que recarrega dispositivos
    - Renderizar LoadingSpinnerComponent durante carregamento
    - Renderizar ErrorMessageComponent em caso de erro
    - Usar @for para iterar sobre dispositivos
    - Usar @if para exibir mensagem de lista vazia
    - Usar classes Tailwind: container-app, grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3, card-hover
    - Garantir botões com touch-target
    - _Requisitos: 2.1, 2.2, 2.3, 2.4, 2.5, 2.6, 7.4, 8.1, 8.2, 8.4, 10.1, 10.2, 10.3, 10.4, 10.5, 10.6, 10.11, 10.12, 10.13_
  
  - [ ]* 10.2 Escrever teste de propriedade para exibição completa de dispositivos
    - **Propriedade 6: Exibição Completa de Dispositivos**
    - **Valida: Requisitos 2.1**
  
  - [ ]* 10.3 Escrever teste de propriedade para navegação
    - **Propriedade 7: Navegação para Detalhes de Dispositivo**
    - **Valida: Requisitos 2.5**
  
  - [ ]* 10.4 Escrever testes unitários para estados de loading e erro
    - Testar exibição de LoadingSpinnerComponent
    - Testar exibição de ErrorMessageComponent
    - Testar caso de lista vazia
    - _Requisitos: 2.2, 2.3, 2.4_
  
  - [ ]* 10.5 Escrever teste de propriedade para atualização de signals após async
    - **Propriedade 18: Atualização de Signals Após Operações Assíncronas**
    - **Valida: Requisitos 8.4**

- [x] 11. Checkpoint - Verificar fluxo de autenticação e listagem
  - Garantir que todos os testes passam, perguntar ao usuário se há dúvidas.

- [x] 12. Implementar componente de formulário de comando (CommandFormComponent)
  - [x] 12.1 Criar CommandFormComponent standalone
    - Criar input signals para deviceId e command
    - Criar output signal commandExecuted
    - Criar signal para form (FormGroup)
    - Criar signals para isExecuting e executionResult
    - Criar computed signals hasParameters e isFormValid
    - Implementar método buildForm() que gera FormGroup dinamicamente
    - Criar FormControl para cada parâmetro com validação required
    - Implementar método onExecute() que chama DeviceService.executeCommand()
    - Implementar método onReset() que limpa formulário
    - Exibir resultado via NotificationService
    - Emitir evento commandExecuted
    - Usar @for para renderizar campos dinamicamente
    - Usar @if para exibir botão sem campos quando não há parâmetros
    - Usar classes Tailwind: card, input, label, btn-primary, btn-secondary
    - Aplicar ChangeDetectionStrategy.OnPush
    - _Requisitos: 4.1, 4.2, 4.3, 4.4, 4.6, 5.1, 5.2, 5.3, 5.4, 5.5, 8.1, 8.2, 10.1, 10.2, 10.3, 10.4, 10.5, 10.6, 10.10, 10.11, 10.12_
  
  - [ ]* 12.2 Escrever teste de propriedade para geração dinâmica de campos
    - **Propriedade 10: Geração Dinâmica de Campos de Formulário**
    - **Valida: Requisitos 4.1**
  
  - [ ]* 12.3 Escrever teste de propriedade para campos rotulados
    - **Propriedade 11: Campos Rotulados para Parâmetros**
    - **Valida: Requisitos 4.3**
  
  - [ ]* 12.4 Escrever teste de propriedade para validação de formulário
    - **Propriedade 12: Validação de Formulário de Comando**
    - **Valida: Requisitos 4.4, 4.6**
  
  - [ ]* 12.5 Escrever teste de propriedade para requisição completa
    - **Propriedade 13: Requisição Completa de Execução de Comando**
    - **Valida: Requisitos 5.1**
  
  - [ ]* 12.6 Escrever teste de propriedade para reabilitação de botão
    - **Propriedade 14: Reabilitação de Botão Após Execução**
    - **Valida: Requisitos 5.5**
  
  - [ ]* 12.7 Escrever testes unitários para estados de execução
    - Testar exibição de loading durante execução
    - Testar desabilitação de botão durante execução
    - Testar caso de comando sem parâmetros
    - _Requisitos: 4.2, 5.2_

- [x] 13. Implementar componente de detalhes do dispositivo (DeviceDetailComponent)
  - [x] 13.1 Criar DeviceDetailComponent standalone
    - Extrair deviceId dos parâmetros da rota usando inject(ActivatedRoute)
    - Criar signals para device, selectedCommand, isLoading, errorMessage
    - Criar computed signal hasCommands
    - Implementar método loadDevice() que chama DeviceService.getDeviceById()
    - Implementar método onCommandSelect(command) que atualiza selectedCommand
    - Implementar método onBackToList() que navega para /devices
    - Renderizar informações do dispositivo (identifier, description, manufacturer, url)
    - Renderizar lista de comandos com @for
    - Renderizar CommandFormComponent quando comando é selecionado com @if
    - Renderizar LoadingSpinnerComponent durante carregamento
    - Renderizar ErrorMessageComponent em caso de erro
    - Usar @if para exibir mensagem quando não há comandos
    - Usar classes Tailwind: container-app, card, badge-primary, btn-outline, grid gap-4
    - Garantir botões com touch-target
    - _Requisitos: 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 7.4, 8.1, 8.2, 10.1, 10.2, 10.3, 10.4, 10.5, 10.6, 10.11, 10.12_
  
  - [ ]* 13.2 Escrever teste de propriedade para renderização completa de informações
    - **Propriedade 8: Renderização Completa de Informações do Dispositivo**
    - **Valida: Requisitos 3.1**
  
  - [ ]* 13.3 Escrever teste de propriedade para exibição de todos os comandos
    - **Propriedade 9: Exibição de Todos os Comandos**
    - **Valida: Requisitos 3.5**
  
  - [ ]* 13.4 Escrever testes unitários para estados e navegação
    - Testar extração de deviceId da rota
    - Testar exibição de loading e erro
    - Testar caso de dispositivo sem comandos
    - Testar navegação de volta para lista
    - _Requisitos: 3.2, 3.3, 3.4_

- [x] 14. Configurar roteamento da aplicação
  - Criar auth.routes.ts com rota para LoginComponent
  - Criar devices.routes.ts com rotas para DeviceListComponent e DeviceDetailComponent
  - Configurar app.routes.ts com lazy loading e AuthGuard
  - Configurar redirect padrão para /login
  - Configurar wildcard route para /login
  - _Requisitos: 1.5, 10.1_

- [x] 15. Implementar componente raiz (AppComponent)
  - Criar AppComponent standalone com router-outlet
  - Adicionar NotificationToastComponent no template
  - Usar classes Tailwind: min-h-screen bg-secondary-50
  - Configurar meta tags para responsividade (já configurado no index.html)
  - _Requisitos: 7.1, 7.2, 7.3, 10.1, 10.4_

- [x] 16. Checkpoint - Verificar fluxo completo
  - Garantir que todos os testes passam, perguntar ao usuário se há dúvidas.

- [x] 17. Implementar estilos responsivos e acessibilidade
  - [x] 17.1 Verificar estilos globais Tailwind (styles.scss)
    - Confirmar que @tailwind directives estão configuradas
    - Verificar classes utilitárias customizadas (btn, card, input, badge)
    - Confirmar variáveis de cores e breakpoints no tailwind.config.js
    - _Requisitos: 7.1, 7.2, 7.3_
  
  - [x] 17.2 Verificar estilos responsivos em todos os componentes
    - Confirmar uso de classes responsivas Tailwind (sm:, md:, lg:)
    - Verificar layouts grid/flex responsivos
    - Garantir touch-target em todos os elementos interativos
    - Testar em diferentes viewports (mobile, tablet, desktop)
    - _Requisitos: 7.1, 7.2, 7.3, 7.4, 7.5_
  
  - [ ]* 17.3 Escrever teste de propriedade para tamanhos de alvos de toque
    - **Propriedade 17: Tamanhos Mínimos de Alvos de Toque**
    - **Valida: Requisitos 7.4**

- [x] 18. Configurar biblioteca de property-based testing
  - Instalar fast-check: npm install --save-dev fast-check
  - Criar arquivo de configuração para testes de propriedade
  - Criar geradores customizados (deviceArbitrary, commandArbitrary, etc.)
  - Configurar numRuns: 100 para todos os testes de propriedade
  - _Requisitos: Estratégia de Testes_

- [x] 19. Implementar validações e tratamento de erros adicionais
  - Adicionar validadores customizados para formulários se necessário
  - Implementar mensagens de erro amigáveis mapeadas por código
  - Adicionar logging de erros para debugging
  - Testar todos os cenários de erro documentados
  - _Requisitos: 6.1, 6.2, 6.3, 6.4, 6.6_

- [x] 20. Otimizações de performance
  - Verificar uso correto de OnPush em todos os componentes
  - Verificar uso de trackBy em loops @for
  - Implementar lazy loading de rotas
  - Otimizar bundle size
  - _Requisitos: 8.3, 10.4_

- [x] 21. Checkpoint final - Testes e validação
  - Executar todos os testes unitários e de propriedade
  - Verificar cobertura de código (meta: >80%)
  - Testar fluxo completo manualmente
  - Testar responsividade em diferentes dispositivos
  - Verificar acessibilidade básica
  - Garantir que todos os testes passam, perguntar ao usuário se há dúvidas.

- [x] 22. Documentação e refinamentos finais
  - Atualizar README.md com instruções de instalação e execução
  - Documentar variáveis de ambiente
  - Adicionar comentários JSDoc em interfaces e métodos públicos
  - Revisar e limpar código
  - _Requisitos: Todos_

## Notas

- Tarefas marcadas com `*` são opcionais e podem ser puladas para um MVP mais rápido
- Cada tarefa referencia requisitos específicos para rastreabilidade
- Checkpoints garantem validação incremental
- Testes de propriedade validam propriedades universais de correção
- Testes unitários validam exemplos específicos e casos edge
- A implementação segue uma abordagem bottom-up: infraestrutura → serviços → componentes → integração
