# Documentação de Endpoints - API de Gerenciamento de Dispositivos IoT

## Informações Gerais

**Base URL**: `http://localhost:5045` (desenvolvimento)  
**Autenticação**: Basic Authentication  
**Content-Type**: `application/json`

### Credenciais de Desenvolvimento
- **Username**: `admin`
- **Password**: `admin123`
- **Header Authorization**: `Basic YWRtaW46YWRtaW4xMjM=`

---

## Endpoints Disponíveis

### 1. Listar Dispositivos
Retorna uma lista contendo os identificadores dos dispositivos cadastrados na plataforma.

**Método**: `GET`  
**URL**: `/api/device`  
**Autenticação**: Requerida

#### Request
```http
GET /api/device HTTP/1.1
Host: localhost:5045
Authorization: Basic YWRtaW46YWRtaW4xMjM=
```

#### Response Success (200)
```json
{
  "isSuccess": true,
  "value": {
    "devices": ["device-001", "device-002", "device-003"]
  },
  "errors": []
}
```

#### Response Error (401)
```json
{
  "type": "https://tools.ietf.org/html/rfc7235#section-3.1",
  "title": "Unauthorized",
  "status": 401
}
```

---

### 2. Criar Dispositivo
Cadastra um novo dispositivo na plataforma.

**Método**: `POST`  
**URL**: `/api/device`  
**Autenticação**: Requerida

#### Request
```http
POST /api/device HTTP/1.1
Host: localhost:5045
Authorization: Basic YWRtaW46YWRtaW4xMjM=
Content-Type: application/json

{
  "identifier": "device-004",
  "description": "Sensor de temperatura ambiente",
  "manufacturer": "Acme Corp",
  "url": "192.168.1.100:8080",
  "commands": [
    {
      "name": "getTemperature",
      "description": "Obtém a temperatura atual",
      "command": {
        "commandString": "GET_TEMP",
        "parameters": []
      }
    },
    {
      "name": "setThreshold",
      "description": "Define o limite de temperatura",
      "command": {
        "commandString": "SET_THRESHOLD",
        "parameters": [
          {
            "name": "value",
            "description": "Valor do limite em Celsius"
          }
        ]
      }
    }
  ]
}
```

#### Response Success (201)
```http
HTTP/1.1 201 Created
Location: http://localhost:5045/api/device/device-004
Content-Type: application/json

{
  "isSuccess": true,
  "value": {
    "identifier": "device-004",
    "description": "Sensor de temperatura ambiente",
    "manufacturer": "Acme Corp",
    "url": "192.168.1.100:8080",
    "commands": [...]
  },
  "errors": []
}
```

#### Response Error (400)
```json
{
  "isSuccess": false,
  "value": null,
  "errors": [
    {
      "code": "DEVICE_ALREADY_EXISTS",
      "message": "Já existe um dispositivo com o identificador 'device-004'"
    }
  ]
}
```

---

### 3. Obter Dispositivo por ID
Retorna os detalhes de um dispositivo específico.

**Método**: `GET`  
**URL**: `/api/device/{id}`  
**Autenticação**: Requerida

#### Request
```http
GET /api/device/device-001 HTTP/1.1
Host: localhost:5045
Authorization: Basic YWRtaW46YWRtaW4xMjM=
```

#### Response Success (200)
```json
{
  "isSuccess": true,
  "value": {
    "identifier": "device-001",
    "description": "Sensor de temperatura",
    "manufacturer": "Acme Corp",
    "url": "192.168.1.100:8080",
    "commands": [
      {
        "name": "getTemperature",
        "description": "Obtém a temperatura atual",
        "command": {
          "commandString": "GET_TEMP",
          "parameters": []
        }
      }
    ]
  },
  "errors": []
}
```

#### Response Error (404)
```json
{
  "isSuccess": false,
  "value": null,
  "errors": [
    {
      "code": "DEVICE_NOT_FOUND",
      "message": "Dispositivo com identificador 'device-999' não foi encontrado"
    }
  ]
}
```

---

### 4. Atualizar Dispositivo
Atualiza os dados de um dispositivo existente.

**Método**: `PUT`  
**URL**: `/api/device/{id}`  
**Autenticação**: Requerida

#### Request
```http
PUT /api/device/device-001 HTTP/1.1
Host: localhost:5045
Authorization: Basic YWRtaW46YWRtaW4xMjM=
Content-Type: application/json

{
  "identifier": "device-001",
  "description": "Sensor de temperatura e umidade (atualizado)",
  "manufacturer": "Acme Corp",
  "url": "192.168.1.101:8080",
  "commands": [...]
}
```

#### Response Success (200)
```json
{
  "isSuccess": true,
  "value": {
    "identifier": "device-001",
    "description": "Sensor de temperatura e umidade (atualizado)",
    "manufacturer": "Acme Corp",
    "url": "192.168.1.101:8080",
    "commands": [...]
  },
  "errors": []
}
```

#### Response Error (404)
```json
{
  "isSuccess": false,
  "value": null,
  "errors": [
    {
      "code": "DEVICE_NOT_FOUND",
      "message": "Dispositivo com identificador 'device-001' não foi encontrado"
    }
  ]
}
```

---

### 5. Deletar Dispositivo
Remove um dispositivo da plataforma.

**Método**: `DELETE`  
**URL**: `/api/device/{id}`  
**Autenticação**: Requerida

#### Request
```http
DELETE /api/device/device-001 HTTP/1.1
Host: localhost:5045
Authorization: Basic YWRtaW46YWRtaW4xMjM=
```

#### Response Success (200)
```json
{
  "isSuccess": true,
  "value": {
    "identifier": "device-001",
    "description": "Sensor de temperatura",
    "manufacturer": "Acme Corp",
    "url": "192.168.1.100:8080",
    "commands": [...]
  },
  "errors": []
}
```

#### Response Error (404)
```json
{
  "isSuccess": false,
  "value": null,
  "errors": [
    {
      "code": "DEVICE_NOT_FOUND",
      "message": "Dispositivo com identificador 'device-001' não foi encontrado"
    }
  ]
}
```

---

### 6. Executar Comando
Executa um comando em um dispositivo IoT.

**Método**: `POST`  
**URL**: `/api/device/{id}/execute-command`  
**Autenticação**: Requerida

#### Request
```http
POST /api/device/device-001/execute-command HTTP/1.1
Host: localhost:5045
Authorization: Basic YWRtaW46YWRtaW4xMjM=
Content-Type: application/json

{
  "deviceId": "device-001",
  "command": "setThreshold",
  "parameters": {
    "value": "25"
  }
}
```

#### Response Success (200)
```json
{
  "isSuccess": true,
  "value": {
    "success": true,
    "response": "Threshold set to 25°C",
    "error": null
  },
  "errors": []
}
```

#### Response Error - Comando não encontrado (400)
```json
{
  "isSuccess": false,
  "value": null,
  "errors": [
    {
      "code": "COMMAND_NOT_FOUND",
      "message": "Comando 'invalidCommand' não encontrado no dispositivo 'device-001'"
    }
  ]
}
```

#### Response Error - Parâmetros faltando (400)
```json
{
  "isSuccess": false,
  "value": null,
  "errors": [
    {
      "code": "MISSING_PARAMETERS",
      "message": "Parâmetro obrigatório 'value' não foi fornecido"
    }
  ]
}
```

#### Response Error - Dispositivo não encontrado (404)
```json
{
  "isSuccess": false,
  "value": null,
  "errors": [
    {
      "code": "DEVICE_NOT_FOUND",
      "message": "Dispositivo com identificador 'device-999' não foi encontrado"
    }
  ]
}
```

---

## Modelos de Dados TypeScript para Angular 20

### Interfaces Base

```typescript
// src/app/models/api-response.model.ts
export interface ApiResponse<T> {
  isSuccess: boolean;
  value: T | null;
  errors: ErrorDetail[];
}

export interface ErrorDetail {
  code: string;
  message: string;
}
```

### Modelos de Dispositivo

```typescript
// src/app/models/device.model.ts
export interface Device {
  identifier: string;
  description: string;
  manufacturer: string;
  url: string;
  commands: CommandDescription[];
}

export interface DeviceList {
  devices: string[];
}

export interface CommandDescription {
  name: string;
  description: string;
  command: Command;
}

export interface Command {
  commandString: string;
  parameters: Parameter[];
}

export interface Parameter {
  name: string;
  description: string;
}
```

### Modelos de Execução de Comando

```typescript
// src/app/models/command-execution.model.ts
export interface CommandExecutionRequest {
  deviceId: string;
  command: string;
  parameters: Record<string, string>;
}

export interface CommandExecutionResult {
  success: boolean;
  response: string;
  error: string | null;
}
```

---

## Serviço Angular 20 - Exemplo de Implementação

```typescript
// src/app/services/device.service.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { 
  ApiResponse, 
  Device, 
  DeviceList, 
  CommandExecutionRequest, 
  CommandExecutionResult 
} from '../models';

@Injectable({
  providedIn: 'root'
})
export class DeviceService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = 'http://localhost:5045/api/device';
  
  // Credenciais de desenvolvimento (em produção, usar variáveis de ambiente)
  private readonly credentials = btoa('admin:admin123');
  
  private getHeaders(): HttpHeaders {
    return new HttpHeaders({
      'Content-Type': 'application/json',
      'Authorization': `Basic ${this.credentials}`
    });
  }

  /**
   * Lista todos os dispositivos cadastrados
   */
  getDevices(): Observable<ApiResponse<DeviceList>> {
    return this.http.get<ApiResponse<DeviceList>>(
      this.baseUrl,
      { headers: this.getHeaders() }
    );
  }

  /**
   * Obtém detalhes de um dispositivo específico
   */
  getDeviceById(id: string): Observable<ApiResponse<Device>> {
    return this.http.get<ApiResponse<Device>>(
      `${this.baseUrl}/${id}`,
      { headers: this.getHeaders() }
    );
  }

  /**
   * Cria um novo dispositivo
   */
  createDevice(device: Device): Observable<ApiResponse<Device>> {
    return this.http.post<ApiResponse<Device>>(
      this.baseUrl,
      device,
      { headers: this.getHeaders() }
    );
  }

  /**
   * Atualiza um dispositivo existente
   */
  updateDevice(id: string, device: Device): Observable<ApiResponse<Device>> {
    return this.http.put<ApiResponse<Device>>(
      `${this.baseUrl}/${id}`,
      device,
      { headers: this.getHeaders() }
    );
  }

  /**
   * Remove um dispositivo
   */
  deleteDevice(id: string): Observable<ApiResponse<Device>> {
    return this.http.delete<ApiResponse<Device>>(
      `${this.baseUrl}/${id}`,
      { headers: this.getHeaders() }
    );
  }

  /**
   * Executa um comando em um dispositivo
   */
  executeCommand(
    deviceId: string, 
    request: CommandExecutionRequest
  ): Observable<ApiResponse<CommandExecutionResult>> {
    return this.http.post<ApiResponse<CommandExecutionResult>>(
      `${this.baseUrl}/${deviceId}/execute-command`,
      request,
      { headers: this.getHeaders() }
    );
  }
}
```

---

## Exemplo de Uso em Componente Angular 20

```typescript
// src/app/components/device-list/device-list.component.ts
import { Component, OnInit, inject, signal } from '@angular/core';
import { DeviceService } from '../../services/device.service';
import { Device } from '../../models';

@Component({
  selector: 'app-device-list',
  standalone: true,
  templateUrl: './device-list.component.html'
})
export class DeviceListComponent implements OnInit {
  private readonly deviceService = inject(DeviceService);
  
  devices = signal<string[]>([]);
  loading = signal<boolean>(false);
  error = signal<string | null>(null);

  ngOnInit(): void {
    this.loadDevices();
  }

  loadDevices(): void {
    this.loading.set(true);
    this.error.set(null);

    this.deviceService.getDevices().subscribe({
      next: (response) => {
        if (response.isSuccess && response.value) {
          this.devices.set(response.value.devices);
        } else {
          const errorMsg = response.errors[0]?.message || 'Erro desconhecido';
          this.error.set(errorMsg);
        }
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set('Erro ao carregar dispositivos');
        this.loading.set(false);
        console.error('Erro:', err);
      }
    });
  }

  executeCommand(deviceId: string, commandName: string, params: Record<string, string>): void {
    const request = {
      deviceId,
      command: commandName,
      parameters: params
    };

    this.deviceService.executeCommand(deviceId, request).subscribe({
      next: (response) => {
        if (response.isSuccess && response.value) {
          console.log('Comando executado:', response.value.response);
        } else {
          console.error('Erro:', response.errors);
        }
      },
      error: (err) => {
        console.error('Erro ao executar comando:', err);
      }
    });
  }
}
```

---

## Configuração do HttpClient no Angular 20

```typescript
// src/app/app.config.ts
import { ApplicationConfig } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';

export const appConfig: ApplicationConfig = {
  providers: [
    provideHttpClient(
      // Adicione interceptors se necessário
    )
  ]
};
```

---

## Tratamento de Erros - Interceptor (Opcional)

```typescript
// src/app/interceptors/error.interceptor.ts
import { HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  return next(req).pipe(
    catchError((error) => {
      if (error.status === 401) {
        console.error('Não autorizado - verifique as credenciais');
      } else if (error.status === 404) {
        console.error('Recurso não encontrado');
      } else if (error.status === 500) {
        console.error('Erro interno do servidor');
      }
      return throwError(() => error);
    })
  );
};
```

---

## Variáveis de Ambiente

```typescript
// src/environments/environment.ts
export const environment = {
  production: false,
  apiUrl: 'http://localhost:5045/api',
  auth: {
    username: 'admin',
    password: 'admin123'
  }
};

// src/environments/environment.prod.ts
export const environment = {
  production: true,
  apiUrl: 'https://api.producao.com/api',
  auth: {
    username: '', // Obter de variáveis de ambiente seguras
    password: ''
  }
};
```

---

## Notas Importantes

1. **Segurança**: Em produção, NUNCA armazene credenciais no código. Use variáveis de ambiente ou serviços de autenticação OAuth2/JWT.

2. **CORS**: Certifique-se de que a API está configurada para aceitar requisições do domínio do Angular.

3. **HTTPS**: Em produção, sempre use HTTPS para proteger as credenciais Basic Auth.

4. **Tratamento de Erros**: Implemente tratamento robusto de erros em todos os métodos do serviço.

5. **Loading States**: Use signals ou observables para gerenciar estados de carregamento na UI.

6. **Cancelamento de Requisições**: Considere usar `takeUntil` ou `takeUntilDestroyed` para cancelar requisições quando componentes forem destruídos.

---

## Testando a API

### Usando curl
```bash
# Listar dispositivos
curl -X GET "http://localhost:5045/api/device" -u admin:admin123

# Criar dispositivo
curl -X POST "http://localhost:5045/api/device" \
  -u admin:admin123 \
  -H "Content-Type: application/json" \
  -d '{"identifier":"test-001","description":"Test Device","manufacturer":"Test","url":"localhost:8080","commands":[]}'

# Executar comando
curl -X POST "http://localhost:5045/api/device/test-001/execute-command" \
  -u admin:admin123 \
  -H "Content-Type: application/json" \
  -d '{"deviceId":"test-001","command":"getStatus","parameters":{}}'
```
