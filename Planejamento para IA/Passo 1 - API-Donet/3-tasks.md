# Tasks - API de Gerenciamento de Dispositivos IoT

## 1. Configuração e Modelos Base ✅
- [x] 1.1 Criar modelos de configuração em Core/Generic/Model/ExternalServicesConfiguration.cs (Requisito 4, 5, 8)
- [x] 1.2 Atualizar appsettings.json com URLs da CIoTD API e Python Agent (Requisito 4, 5, 8)
- [x] 1.3 ErrorDetail.cs já existe em Core/Common/
- [x] 1.4 Atualizar ErrorDetail.cs para incluir propriedade Message e construtor compatível (Requisito 7)
- [x] 1.5 Criar ErrorCodes.cs em Core/Common/ com códigos padronizados (Requisito 7)

## 2. Cliente CIoTD API ✅
- [x] 2.1 Criar interface ICIoTDApiClient em Core/DeviceIot/Abstractions/ (Requisito 4)
- [x] 2.2 Implementar CIoTDApiClient em Infrastruture/DeviceIot/Integrations/ (Requisito 4)
- [x] 2.3 Adicionar pacotes NuGet necessários ao Infrastruture.csproj (Microsoft.Extensions.Http.Polly, Polly) (Requisito 8)
- [x] 2.4 Configurar HttpClient com Polly em Infrastruture/DependencyInjection.cs (Requisito 4, 8)
- [x] 2.5 Escrever testes para CIoTDApiClient em Unit.Test/Infrastructure/DeviceIot/Integrations/ (Requisito 10)

## 3. Cliente Python Agent ✅
- [x] 3.1 Criar interface IPythonAgentClient em Core/DeviceIot/Abstractions/ (Requisito 5)
- [x] 3.2 Criar modelos CommandExecutionRequest e CommandExecutionResult em Core/DeviceIot/Models/ (Requisito 3, 5)
- [x] 3.3 Implementar PythonAgentClient em Infrastruture/DeviceIot/Integrations/ (Requisito 5)
- [x] 3.4 Configurar HttpClient com Polly para Python Agent em Infrastruture/DependencyInjection.cs (Requisito 5, 8)
- [x] 3.5 Escrever testes para PythonAgentClient em Unit.Test/Infrastructure/DeviceIot/Integrations/ (Requisito 10)

## 4. Repositório em Memória (OPCIONAL - Fora do Escopo)
- [ ]* 4.1 Criar interface IDeviceRepository em Core/DeviceIot/Abstractions/ (Design - Opcional)
- [ ]* 4.2 Implementar InMemoryDeviceRepository em Infrastruture/DeviceIot/Repository/ (Design - Opcional)
- [ ]* 4.3 Registrar IDeviceRepository no Infrastruture/DependencyInjection.cs (Design - Opcional)

## 5. DeviceService ✅
- [x] 5.1 Adicionar dependências ICIoTDApiClient e IPythonAgentClient no construtor (Requisito 3, 4, 5)
- [x] 5.2 Implementar GetAllDevicesAsync() chamando CIoTD API e retornando Result<DeviceList> (Requisito 1, 4)
- [x] 5.3 Atualizar GetDeviceByIdAsync() para chamar CIoTD API e retornar Result<Device> (Requisito 2, 4)
- [x] 5.4 Criar método ExecuteCommandAsync() com validação e chamada ao Python Agent (Requisito 3, 5, 6)
- [x] 5.5 Atualizar IDeviceService com método ExecuteCommandAsync retornando Result<CommandExecutionResult> (Requisito 3)
- [x] 5.6 Manter CreateDeviceAsync, UpdateDeviceAsync, DeleteDeviceAsync implementados (já existem no código)
- [x] 5.7 Escrever testes unitários para DeviceService em Unit.Test/Core/DeviceIot/ (Requisito 10)

## 6. Endpoint de Execução de Comandos ✅
- [x] 6.1 Adicionar endpoint POST /{id}/execute-command em DeviceIotEndpoints.cs (Requisito 3)
- [x] 6.2 Implementar método ExecuteCommand() com validação e retorno de Result<CommandExecutionResult> (Requisito 3, 6)
- [x] 6.3 Adicionar tratamento de erros específicos (DeviceNotFound, CommandNotFound, MissingParameters) (Requisito 3, 7)

## 7. Endpoints Existentes ✅
- [x] 7.1 Modificar GetDevices() para usar Result<DeviceList> do DeviceService (Requisito 1, 9)
- [x] 7.2 Modificar GetDeviceById() para usar Result<Device> do DeviceService (Requisito 2, 9)
- [x] 7.3 Manter endpoints CreateDevice, UpdateDevice e DeleteDevice (já implementados)

## 8. Configuração Final ✅
- [x] 8.1 Atualizar Infrastruture/DependencyInjection.cs para aceitar IConfiguration (Requisito 8)
- [x] 8.2 Atualizar Api/Program.cs para passar configuration ao AddInfrastructure() (Requisito 8)
- [x] 8.3 Verificar registro de serviços em Core/DependencyInjection.cs (já está correto)
- [ ] 8.4 Testar integração end-to-end via Swagger (Requisito 10)

## 9. Validação (OPCIONAL - Para Implementação Futura)
- [ ]* 9.1 Criar DeviceValidator em Core/DeviceIot/Validators/ usando FluentValidation (Design - Opcional)
- [ ]* 9.2 Criar CommandExecutionRequestValidator em Core/DeviceIot/Validators/ (Design - Opcional)
- [ ]* 9.3 Registrar validadores em Core/DependencyInjection.cs (Design - Opcional)

## 10. Testes e Documentação ✅
- [x] 10.1 Escrever testes unitários para DeviceService (Requisito 10)
  - [x] 10.1.1 Testar GetAllDevicesAsync com sucesso e falha
  - [x] 10.1.2 Testar GetDeviceByIdAsync com sucesso, dispositivo não encontrado e falha de rede
  - [x] 10.1.3 Testar ExecuteCommandAsync com sucesso, dispositivo não encontrado, comando não encontrado e parâmetros faltando
  - [x] 10.1.4 Testar CreateDeviceAsync com sucesso e validação
  - [x] 10.1.5 Testar UpdateDeviceAsync com sucesso e dispositivo não encontrado
  - [x] 10.1.6 Testar DeleteDeviceAsync com sucesso e dispositivo não encontrado
- [x] 10.2 Escrever testes de integração para CIoTDApiClient (Requisito 10)
  - [x] 10.2.1 Testar GetDevicesAsync com mock de HttpClient
  - [x] 10.2.2 Testar GetDeviceByIdAsync com mock de HttpClient
  - [x] 10.2.3 Testar tratamento de erros HTTP (404, 500, timeout)
- [x] 10.3 Escrever testes de integração para PythonAgentClient (Requisito 10)
  - [x] 10.3.1 Testar ExecuteCommandAsync com mock de HttpClient
  - [x] 10.3.2 Testar tratamento de erros HTTP e timeout
- [x] 10.4 Criar ou atualizar README.md com instruções de execução e configuração (Requisito)
- [x] 10.5 Documentar endpoints no Swagger/OpenAPI com exemplos (Requisito)
- [ ] 10.6 Testar integração end-to-end via Swagger com CIoTD API mock e Python Agent (Requisito 10)
