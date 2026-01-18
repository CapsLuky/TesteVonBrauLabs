"""
FastAPI Python Agent - Mock de Dispositivos IoT
Fornece mock dos dados CIoTD e simula execução de comandos Telnet/TCP
"""
from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel, Field
from typing import List, Optional, Dict
import asyncio
from datetime import datetime

app = FastAPI(
    title="Python Agent - IoT Device Mock",
    description="API mock para dispositivos IoT com simulação de protocolo Telnet/TCP",
    version="1.0.0"
)

# Configurar CORS para permitir chamadas do backend C#
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# ==================== MODELOS ====================

class Parameter(BaseModel):
    name: str
    description: str

class Command(BaseModel):
    command: str = Field(..., alias="commandString")
    parameters: List[Parameter] = []

class CommandDescription(BaseModel):
    operation: str
    description: str
    command: Command
    result: str
    format: str

class Device(BaseModel):
    identifier: str
    description: str
    manufacturer: str
    url: str
    commands: List[CommandDescription]

class DeviceList(BaseModel):
    identifiers: List[str]

class CommandExecutionRequest(BaseModel):
    deviceId: str
    command: str
    parameters: Dict[str, str] = {}

class CommandExecutionResult(BaseModel):
    success: bool
    response: Optional[str] = None
    error: Optional[str] = None
    executedAt: str = Field(default_factory=lambda: datetime.utcnow().isoformat())
    _mock: bool = True

# ==================== MOCK DE DISPOSITIVOS ====================

MOCK_DEVICES = {
    "device-001": Device(
        identifier="device-001",
        description="Sensor de Temperatura e Umidade - Agricultura de Precisão",
        manufacturer="Acme IoT Solutions",
        url="telnet://192.168.1.100:23",
        commands=[
            CommandDescription(
                operation="read_temperature",
                description="Lê a temperatura atual do sensor",
                command=Command(
                    commandString="READ_TEMP",
                    parameters=[
                        Parameter(
                            name="unit",
                            description="Unidade de medida: C (Celsius) ou F (Fahrenheit)"
                        )
                    ]
                ),
                result="Temperatura em graus",
                format='{"temperature": float, "unit": string, "timestamp": string}'
            ),
            CommandDescription(
                operation="read_humidity",
                description="Lê a umidade relativa do ar",
                command=Command(
                    commandString="READ_HUM",
                    parameters=[]
                ),
                result="Umidade relativa em porcentagem",
                format='{"humidity": float, "unit": "percent", "timestamp": string}'
            ),
            CommandDescription(
                operation="read_all",
                description="Lê temperatura e umidade simultaneamente",
                command=Command(
                    commandString="READ_ALL",
                    parameters=[
                        Parameter(
                            name="unit",
                            description="Unidade de temperatura: C ou F"
                        )
                    ]
                ),
                result="Temperatura e umidade",
                format='{"temperature": float, "humidity": float, "tempUnit": string, "timestamp": string}'
            )
        ]
    ),
    "device-002": Device(
        identifier="device-002",
        description="Sensor de Umidade do Solo - Irrigação Inteligente",
        manufacturer="AgriTech Devices",
        url="telnet://192.168.1.101:23",
        commands=[
            CommandDescription(
                operation="read_soil_moisture",
                description="Lê a umidade do solo em porcentagem",
                command=Command(
                    commandString="READ_SOIL",
                    parameters=[
                        Parameter(
                            name="depth",
                            description="Profundidade em cm (10, 20, 30)"
                        )
                    ]
                ),
                result="Umidade do solo",
                format='{"moisture": float, "depth": int, "unit": "percent", "timestamp": string}'
            ),
            CommandDescription(
                operation="calibrate",
                description="Calibra o sensor de umidade",
                command=Command(
                    commandString="CALIBRATE",
                    parameters=[]
                ),
                result="Status da calibração",
                format='{"status": string, "message": string}'
            )
        ]
    ),
    "device-003": Device(
        identifier="device-003",
        description="Estação Meteorológica Completa",
        manufacturer="WeatherPro Systems",
        url="telnet://192.168.1.102:23",
        commands=[
            CommandDescription(
                operation="read_weather",
                description="Lê todos os dados meteorológicos",
                command=Command(
                    commandString="READ_WEATHER",
                    parameters=[]
                ),
                result="Dados meteorológicos completos",
                format='{"temperature": float, "humidity": float, "pressure": float, "windSpeed": float, "timestamp": string}'
            ),
            CommandDescription(
                operation="read_wind",
                description="Lê velocidade e direção do vento",
                command=Command(
                    commandString="READ_WIND",
                    parameters=[]
                ),
                result="Dados de vento",
                format='{"speed": float, "direction": string, "unit": "km/h", "timestamp": string}'
            )
        ]
    )
}

# ==================== ENDPOINTS ====================

@app.get("/")
async def root():
    """Endpoint raiz - informações da API"""
    return {
        "service": "Python Agent - IoT Device Mock",
        "version": "1.0.0",
        "status": "running",
        "endpoints": {
            "devices": "GET /devices",
            "device_detail": "GET /devices/{id}",
            "execute_command": "POST /execute",
            "health": "GET /health"
        }
    }

@app.get("/devices", response_model=DeviceList)
async def get_devices():
    """
    Retorna lista de identificadores de dispositivos (mock).
    Corresponde ao endpoint GET /api/device do backend C#.
    """
    return DeviceList(identifiers=list(MOCK_DEVICES.keys()))

@app.get("/devices/{device_id}", response_model=Device)
async def get_device_by_id(device_id: str):
    """
    Retorna detalhes completos de um dispositivo (mock).
    Corresponde ao endpoint GET /api/device/{id} do backend C#.
    """
    if device_id not in MOCK_DEVICES:
        raise HTTPException(
            status_code=404,
            detail=f"Dispositivo {device_id} não encontrado"
        )
    
    return MOCK_DEVICES[device_id]

@app.post("/execute", response_model=CommandExecutionResult)
async def execute_command(request: CommandExecutionRequest):
    """
    Executa comando em dispositivo IoT (simulado).
    Em produção, implementaria lógica de socket TCP/Telnet.
    
    Protocolo Telnet/TCP (para implementação futura):
    - Formato: comando + parâmetros + \\r
    - Terminador obrigatório: \\r (Carriage Return)
    - Resposta: String terminada por \\r
    """
    # Validar se dispositivo existe
    if request.deviceId not in MOCK_DEVICES:
        return CommandExecutionResult(
            success=False,
            response=None,
            error=f"Dispositivo {request.deviceId} não encontrado"
        )
    
    device = MOCK_DEVICES[request.deviceId]
    
    # Validar se comando existe no dispositivo
    command_desc = next(
        (cmd for cmd in device.commands if cmd.operation == request.command),
        None
    )
    
    if not command_desc:
        return CommandExecutionResult(
            success=False,
            response=None,
            error=f"Comando {request.command} não encontrado no dispositivo {request.deviceId}"
        )
    
    # Simular delay de rede/processamento
    await asyncio.sleep(0.1)
    
    # Simular execução do comando e retornar resposta mock
    response_data = await simulate_command_execution(
        request.deviceId,
        request.command,
        request.parameters
    )
    
    return CommandExecutionResult(
        success=True,
        response=response_data,
        error=None
    )

@app.get("/health")
async def health_check():
    """Health check endpoint"""
    return {
        "status": "healthy",
        "service": "python-agent",
        "timestamp": datetime.utcnow().isoformat(),
        "devices_available": len(MOCK_DEVICES)
    }

# ==================== SIMULAÇÃO DE COMANDOS ====================

async def simulate_command_execution(
    device_id: str,
    command: str,
    parameters: Dict[str, str]
) -> str:
    """
    Simula a execução de comando em dispositivo IoT.
    Retorna dados mock baseados no tipo de comando.
    """
    timestamp = datetime.utcnow().isoformat()
    
    # Simular respostas baseadas no comando
    if command == "read_temperature":
        unit = parameters.get("unit", "C")
        temp = 25.5 if unit == "C" else 77.9
        return f'{{"temperature": {temp}, "unit": "{unit}", "timestamp": "{timestamp}"}}'
    
    elif command == "read_humidity":
        return f'{{"humidity": 65.0, "unit": "percent", "timestamp": "{timestamp}"}}'
    
    elif command == "read_all":
        unit = parameters.get("unit", "C")
        temp = 25.5 if unit == "C" else 77.9
        return f'{{"temperature": {temp}, "humidity": 65.0, "tempUnit": "{unit}", "timestamp": "{timestamp}"}}'
    
    elif command == "read_soil_moisture":
        depth = parameters.get("depth", "10")
        moisture = 45.0 if depth == "10" else 52.0 if depth == "20" else 58.0
        return f'{{"moisture": {moisture}, "depth": {depth}, "unit": "percent", "timestamp": "{timestamp}"}}'
    
    elif command == "calibrate":
        return f'{{"status": "success", "message": "Sensor calibrado com sucesso"}}'
    
    elif command == "read_weather":
        return f'{{"temperature": 25.5, "humidity": 65.0, "pressure": 1013.25, "windSpeed": 12.5, "timestamp": "{timestamp}"}}'
    
    elif command == "read_wind":
        return f'{{"speed": 12.5, "direction": "NE", "unit": "km/h", "timestamp": "{timestamp}"}}'
    
    else:
        return f'{{"status": "success", "result": "Comando {command} executado com sucesso (mock)", "timestamp": "{timestamp}"}}'

# ==================== STARTUP ====================

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="0.0.0.0", port=8000)
