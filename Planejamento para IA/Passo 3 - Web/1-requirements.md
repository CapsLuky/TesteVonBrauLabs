# Documento de Requisitos

## Introdução

O Frontend de Gerenciamento de Dispositivos IoT é uma aplicação web Angular 20 que fornece uma interface de usuário para gerenciar dispositivos IoT através da plataforma CIoTD (Community IoT Device). A aplicação permite que usuários autenticados visualizem informações de dispositivos, explorem comandos disponíveis e executem comandos em dispositivos com formulários de parâmetros gerados dinamicamente. O sistema deve seguir as melhores práticas modernas do Angular, incluindo componentes standalone, signals para gerenciamento de estado e estratégia de detecção de mudanças OnPush.

## Glossário

- **Sistema**: A aplicação Angular 20 Frontend de Gerenciamento de Dispositivos IoT
- **Usuário**: Uma pessoa autenticada interagindo com a aplicação
- **Dispositivo**: Um dispositivo IoT registrado na plataforma CIoTD
- **Comando**: Uma operação que pode ser executada em um dispositivo
- **Parâmetro**: Um valor de entrada requerido por um comando
- **API_Backend**: O serviço de API REST que fornece dados de dispositivos e execução de comandos
- **Serviço_Autenticação**: O serviço que gerencia o estado de autenticação do usuário
- **Serviço_Dispositivo**: O serviço que manipula requisições HTTP relacionadas a dispositivos
- **Formulário_Comando**: Um formulário gerado dinamicamente para parâmetros de comando
- **Sistema_Notificação**: O componente de UI que exibe mensagens de sucesso/erro
- **Lista_Dispositivos**: O componente que exibe todos os dispositivos disponíveis
- **Detalhe_Dispositivo**: O componente que mostra informações detalhadas sobre um dispositivo específico

## Requisitos

### Requisito 1: Autenticação de Usuário

**História de Usuário:** Como usuário, eu quero fazer login para acessar a plataforma IoT, para que eu possa gerenciar dispositivos IoT de forma segura.

#### Critérios de Aceitação

1. QUANDO um usuário navega para a aplicação, O Sistema DEVE exibir um formulário de login
2. QUANDO um usuário submete credenciais válidas (admin/admin123), O Sistema DEVE autenticar o usuário e redirecionar para a lista de dispositivos
3. QUANDO um usuário submete credenciais inválidas, O Sistema DEVE exibir uma mensagem de erro e impedir o acesso
4. QUANDO um usuário autenticado atualiza a página, O Sistema DEVE manter o estado de autenticação
5. QUANDO um usuário não autenticado tenta acessar rotas protegidas, O Sistema DEVE redirecionar para a página de login
6. QUANDO um usuário autenticado clica em logout, O Sistema DEVE limpar o estado de autenticação e redirecionar para login

### Requisito 2: Exibição da Lista de Dispositivos

**História de Usuário:** Como usuário, eu quero ver uma lista de todos os dispositivos IoT disponíveis, para que eu possa escolher qual dispositivo gerenciar.

#### Critérios de Aceitação

1. QUANDO um usuário autenticado acessa a página de lista de dispositivos, O Sistema DEVE buscar e exibir todos os identificadores de dispositivos da API_Backend
2. QUANDO a lista de dispositivos está carregando, O Sistema DEVE exibir um indicador de carregamento
3. QUANDO a requisição da lista de dispositivos falha, O Sistema DEVE exibir uma mensagem de erro com opção de tentar novamente
4. QUANDO a lista de dispositivos está vazia, O Sistema DEVE exibir uma mensagem indicando que não há dispositivos disponíveis
5. QUANDO um usuário clica em um identificador de dispositivo, O Sistema DEVE navegar para a página de detalhes do dispositivo
6. QUANDO a lista de dispositivos contém múltiplos dispositivos, O Sistema DEVE exibi-los em um layout responsivo e rolável

### Requisito 3: Exibição de Detalhes do Dispositivo

**História de Usuário:** Como usuário, eu quero visualizar informações detalhadas sobre um dispositivo específico, para que eu possa entender suas capacidades e comandos disponíveis.

#### Critérios de Aceitação

1. QUANDO um usuário navega para uma página de detalhes de dispositivo, O Sistema DEVE buscar e exibir as informações do dispositivo incluindo identificador, descrição, fabricante e URL
2. QUANDO os detalhes do dispositivo estão carregando, O Sistema DEVE exibir um indicador de carregamento
3. QUANDO a requisição de detalhes do dispositivo falha, O Sistema DEVE exibir uma mensagem de erro com navegação de volta para a lista de dispositivos
4. QUANDO um dispositivo não tem comandos, O Sistema DEVE exibir uma mensagem indicando que não há comandos disponíveis
5. QUANDO um dispositivo tem comandos, O Sistema DEVE exibir cada comando com seu nome e descrição
6. QUANDO exibir informações do dispositivo, O Sistema DEVE organizar o conteúdo em um layout claro e legível

### Requisito 4: Formulários Dinâmicos de Parâmetros de Comando

**História de Usuário:** Como usuário, eu quero executar comandos em dispositivos com formulários de parâmetros dinâmicos, para que eu possa interagir com dispositivos sem conhecer os detalhes técnicos antecipadamente.

#### Critérios de Aceitação

1. QUANDO um usuário seleciona um comando, O Sistema DEVE gerar dinamicamente campos de formulário baseados no schema de parâmetros do comando
2. QUANDO um comando não tem parâmetros, O Sistema DEVE exibir um botão de executar sem campos de formulário adicionais
3. QUANDO um comando tem parâmetros, O Sistema DEVE criar campos de entrada rotulados para cada parâmetro com sua descrição
4. QUANDO um usuário tenta executar um comando com parâmetros obrigatórios faltando, O Sistema DEVE impedir o envio e exibir erros de validação
5. QUANDO campos de formulário são gerados, O Sistema DEVE usar tipos de entrada apropriados baseados nas descrições dos parâmetros
6. QUANDO um usuário preenche valores de parâmetros, O Sistema DEVE validar o formato de entrada antes de permitir o envio

### Requisito 5: Execução de Comandos

**História de Usuário:** Como usuário, eu quero executar comandos em dispositivos e ver os resultados, para que eu possa controlar e monitorar dispositivos IoT.

#### Critérios de Aceitação

1. QUANDO um usuário submete uma requisição de execução de comando válida, O Sistema DEVE enviar a requisição para a API_Backend com ID do dispositivo, nome do comando e parâmetros
2. QUANDO uma execução de comando está em progresso, O Sistema DEVE exibir um indicador de carregamento e desabilitar o botão de executar
3. QUANDO uma execução de comando é bem-sucedida, O Sistema DEVE exibir a mensagem de resposta no Sistema_Notificação
4. QUANDO uma execução de comando falha, O Sistema DEVE exibir a mensagem de erro no Sistema_Notificação
5. QUANDO uma execução de comando é concluída, O Sistema DEVE reabilitar o botão de executar para execuções subsequentes
6. QUANDO exibir resultados de comando, O Sistema DEVE formatar a resposta de maneira amigável ao usuário

### Requisito 6: Tratamento de Erros e Feedback ao Usuário

**História de Usuário:** Como usuário, eu quero feedback claro quando operações são bem-sucedidas ou falham, para que eu entenda o que aconteceu e possa tomar ações apropriadas.

#### Critérios de Aceitação

1. QUANDO qualquer requisição de API falha com status 401, O Sistema DEVE exibir um erro de autenticação e redirecionar para login
2. QUANDO qualquer requisição de API falha com status 404, O Sistema DEVE exibir uma mensagem de erro "não encontrado"
3. QUANDO qualquer requisição de API falha com status 500, O Sistema DEVE exibir uma mensagem de erro do servidor
4. QUANDO qualquer requisição de API falha com erros de rede, O Sistema DEVE exibir uma mensagem de erro de conexão
5. QUANDO uma operação é bem-sucedida, O Sistema DEVE exibir uma notificação de sucesso com detalhes relevantes
6. QUANDO exibir mensagens de erro, O Sistema DEVE incluir sugestões acionáveis quando possível
7. QUANDO múltiplos erros ocorrem, O Sistema DEVE exibi-los de maneira priorizada e não sobreposta

### Requisito 7: Design Responsivo

**História de Usuário:** Como usuário, eu quero uma interface responsiva que funcione em diferentes tamanhos de tela, para que eu possa gerenciar dispositivos de vários aparelhos (desktop, tablet, mobile).

#### Critérios de Aceitação

1. QUANDO a aplicação é visualizada em uma tela desktop (>1024px), O Sistema DEVE exibir o conteúdo em um layout multi-coluna
2. QUANDO a aplicação é visualizada em uma tela tablet (768px-1024px), O Sistema DEVE ajustar o layout para um formato de duas colunas ou coluna única
3. QUANDO a aplicação é visualizada em uma tela mobile (<768px), O Sistema DEVE exibir o conteúdo em um layout de coluna única e amigável ao toque
4. QUANDO elementos interativos são exibidos em dispositivos touch, O Sistema DEVE garantir tamanhos mínimos de alvo de toque de 44x44 pixels
5. QUANDO formulários são exibidos em dispositivos mobile, O Sistema DEVE empilhar campos de formulário verticalmente para facilitar a entrada
6. QUANDO elementos de navegação são exibidos em telas pequenas, O Sistema DEVE fornecer um padrão de navegação amigável ao mobile

### Requisito 8: Gerenciamento de Estado

**História de Usuário:** Como desenvolvedor, eu quero gerenciamento de estado previsível usando Angular Signals, para que a aplicação seja mantível e tenha desempenho eficiente.

#### Critérios de Aceitação

1. QUANDO o estado do componente muda, O Sistema DEVE usar signals do Angular para atualizações de estado reativas
2. QUANDO estado derivado é necessário, O Sistema DEVE usar computed signals para calcular valores
3. QUANDO atualizações de estado ocorrem, O Sistema DEVE disparar detecção de mudanças apenas para componentes afetados usando estratégia OnPush
4. QUANDO operações assíncronas são concluídas, O Sistema DEVE atualizar signals para refletir o novo estado
5. QUANDO múltiplos componentes compartilham estado, O Sistema DEVE usar serviços com signals para gerenciamento de estado centralizado
6. QUANDO mudanças de estado precisam disparar efeitos colaterais, O Sistema DEVE usar effect() para efeitos colaterais reativos

### Requisito 9: Comunicação HTTP

**História de Usuário:** Como desenvolvedor, eu quero comunicação HTTP robusta com a API backend, para que a aplicação troque dados com o servidor de forma confiável.

#### Critérios de Aceitação

1. QUANDO fazer requisições HTTP, O Sistema DEVE incluir cabeçalhos de Autenticação Básica com credenciais codificadas em base64
2. QUANDO fazer requisições HTTP, O Sistema DEVE definir o cabeçalho Content-Type como application/json
3. QUANDO respostas HTTP são recebidas, O Sistema DEVE analisar a estrutura wrapper ApiResponse
4. QUANDO respostas HTTP contêm array de erros, O Sistema DEVE extrair e exibir mensagens de erro
5. QUANDO requisições HTTP falham, O Sistema DEVE tratar erros graciosamente e fornecer feedback ao usuário
6. QUANDO fazer múltiplas requisições concorrentes, O Sistema DEVE gerenciar o ciclo de vida das requisições para prevenir vazamentos de memória

### Requisito 10: Qualidade de Código e Melhores Práticas

**História de Usuário:** Como desenvolvedor, eu quero que a base de código siga as melhores práticas do Angular 20, para que a aplicação seja mantível, testável e performática.

#### Critérios de Aceitação

1. QUANDO criar componentes, O Sistema DEVE usar componentes standalone sem NgModules
2. QUANDO definir inputs e outputs de componentes, O Sistema DEVE usar funções input() e output() ao invés de decorators
3. QUANDO injetar dependências, O Sistema DEVE usar a função inject() ao invés de injeção por construtor
4. QUANDO definir detecção de mudanças, O Sistema DEVE usar ChangeDetectionStrategy.OnPush para todos os componentes
5. QUANDO manipular observables em templates, O Sistema DEVE usar o pipe async para gerenciamento automático de subscrições
6. QUANDO implementar controle de fluxo em templates, O Sistema DEVE usar controle de fluxo nativo (@if, @for, @switch) ao invés de diretivas estruturais
7. QUANDO fazer binding de classes CSS, O Sistema DEVE usar class bindings ao invés de ngClass
8. QUANDO fazer binding de estilos, O Sistema DEVE usar style bindings ao invés de ngStyle
9. QUANDO criar serviços, O Sistema DEVE usar providedIn: 'root' para serviços singleton
10. QUANDO trabalhar com formulários, O Sistema DEVE usar Reactive Forms ao invés de Template-driven forms
11. QUANDO gerenciar estado local de componentes, O Sistema DEVE usar Angular Signals obrigatoriamente
12. QUANDO trabalhar com operações assíncronas e streams de dados, O Sistema DEVE usar RxJS obrigatoriamente
13. QUANDO combinar Signals e RxJS, O Sistema DEVE usar toSignal() e toObservable() para interoperabilidade
