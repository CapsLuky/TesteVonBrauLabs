"""
FastAPI Device Agent API - Aplicação Principal

Este módulo inicializa a aplicação FastAPI com todos os middlewares,
configurações e endpoints necessários para a API do Agente de Dispositivos.

English:
This module initializes the FastAPI application with all necessary
middleware, configuration, and endpoints for the Device Agent API.
"""

import asyncio
import time
from contextlib import asynccontextmanager
from typing import Annotated

from fastapi import Depends, FastAPI, Request

from fastapi.responses import JSONResponse
from slowapi import Limiter, _rate_limit_exceeded_handler
from slowapi.util import get_remote_address
from slowapi.errors import RateLimitExceeded

# Local imports
from app.config import config
from app.utils.logger import setup_logging, get_logger
from app.models.request import CommandRequest, ValidationRequest
from app.models.response import (
    HealthResponse,
    CommandResponse,
    ValidationResponse,
    ErrorDetail
)
from app.models.device import Device, DeviceList
from app.data.mock_devices import get_all_device_identifiers, get_device_by_id, validate_command
from app.services.device_service import DeviceService


# Track application start time for uptime calculation
app_start_time = time.time()

# Setup structured logging
setup_logging(log_level=config.log_level, log_format=config.log_format)
logger = get_logger(__name__)

# Initialize rate limiter
limiter = Limiter(
    key_func=get_remote_address,
    default_limits=[]  # No default limits, we'll apply per-endpoint
)


# Injeção de dependência para DeviceService / Dependency injection for DeviceService
def get_device_service() -> DeviceService:
    """
    Injeção de dependência para DeviceService.
    
    Retorna uma instância configurada do DeviceService baseada na configuração
    da aplicação. Este padrão permite melhor testabilidade e segue as melhores
    práticas do FastAPI.
    
    Retorna:
        DeviceService: Instância do serviço configurada
    
    ---
    English:
    Dependency injection for DeviceService.
    
    Returns a configured DeviceService instance based on application config.
    This pattern allows for better testability and follows FastAPI best practices.
    
    Returns:
        DeviceService: Configured service instance
    """
    service = DeviceService(
        use_mock=config.use_mock,
        tcp_timeout=config.tcp_timeout
    )
    if not config.use_mock:
        for identifier, (host, port) in config.destinations.items():
            service.implementation.register_device(identifier, host, port)
    return service


@asynccontextmanager
async def lifespan(app: FastAPI):
    """
    Gerenciador do ciclo de vida da aplicação.
    
    Gerencia eventos de inicialização e encerramento da aplicação FastAPI.
    Durante a inicialização, valida a configuração e registra informações
    do serviço. Durante o encerramento, registra o desligamento.
    
    Args:
        app: Instância da aplicação FastAPI
    
    Yields:
        None: Controle retorna para a aplicação durante sua execução
    
    ---
    English:
    Application lifespan manager.
    
    Handles startup and shutdown events for the FastAPI application.
    """
    # Startup
    logger.info(
        "Starting Device Agent API",
        extra={
            "service": config.service_name,
            "version": config.service_version,
            "mock_mode": config.use_mock,
        }
    )
    
    # Validate configuration
    try:
        config.validate_config()
        logger.info("Configuration validated successfully")
    except ValueError as e:
        logger.error(f"Configuration validation failed: {e}")
        raise
    
    yield
    
    # Shutdown
    logger.info("Shutting down Device Agent API")


# Initialize FastAPI application
app = FastAPI(
    title="Device Agent API",
    version=config.service_version,
    description=(
        "IoT Device Communication Proxy - Translates HTTP REST requests "
        "to TCP/Telnet commands for IoT devices in precision agriculture systems"
    ),
    lifespan=lifespan,
)

# Add rate limiter state to app
app.state.limiter = limiter

# Handler customizado para limite de taxa excedido / Custom rate limit exceeded handler
@app.exception_handler(RateLimitExceeded)
async def custom_rate_limit_handler(request: Request, exc: RateLimitExceeded):
    """
    Handler customizado para erros de limite de taxa excedido.
    
    Retorna HTTP 429 com cabeçalho Retry-After indicando quando o cliente
    pode tentar novamente a requisição. Usa janela deslizante de 60 segundos.
    
    Args:
        request: Objeto Request do FastAPI
        exc: Exceção RateLimitExceeded
    
    Returns:
        JSONResponse: Resposta com status 429 e cabeçalho Retry-After
    
    ---
    English:
    Custom handler for rate limit exceeded errors.
    
    Returns HTTP 429 with Retry-After header indicating when the client
    can retry the request.
    """
    # Calculate retry-after time (in seconds until the limit resets)
    # slowapi uses a sliding window, so we return 60 seconds (1 minute)
    retry_after = 60
    
    response = JSONResponse(
        status_code=429,
        content={"error": "Rate limit exceeded"},
        headers={"Retry-After": str(retry_after)}
    )
    
    return response


# Handlers globais de exceção para consistência em toda a aplicação
# Global exception handlers for application-wide consistency

@app.exception_handler(asyncio.TimeoutError)
async def timeout_exception_handler(request: Request, exc: asyncio.TimeoutError):
    """
    Handler global para asyncio.TimeoutError.
    
    Retorna HTTP 504 Gateway Timeout com formato de resposta de erro padronizado.
    Registra a exceção com contexto completo e stack trace.
    
    Args:
        request: Objeto Request do FastAPI
        exc: Exceção de timeout
    
    Returns:
        JSONResponse: Resposta com código de status HTTP 504
    
    Valida: Requisitos 5.2, 5.5
    
    ---
    English:
    Global handler for asyncio.TimeoutError.
    
    Returns HTTP 504 Gateway Timeout with standardized error response format.
    Logs the exception with full context and stack trace.
    
    Args:
        request: The FastAPI request object
        exc: The timeout exception
    
    Returns:
        JSONResponse with HTTP 504 status code
    
    Validates: Requirements 5.2, 5.5
    """
    error_message = "Operation timed out - device did not respond within the configured timeout period"
    
    # Log exception with full context and stack trace
    logger.error(
        "Timeout error occurred",
        extra={
            "error_code": "DEVICE_TIMEOUT",
            "error_message": error_message,
            "path": request.url.path,
            "method": request.method,
            "client_host": request.client.host if request.client else None,
        },
        exc_info=True
    )
    
    return JSONResponse(
        status_code=504,
        content={
            "success": False,
            "error": {
                "code": "DEVICE_TIMEOUT",
                "message": error_message
            }
        }
    )


@app.exception_handler(ConnectionError)
async def connection_exception_handler(request: Request, exc: ConnectionError):
    """
    Handler global para ConnectionError.
    
    Retorna HTTP 503 Service Unavailable com formato de resposta de erro padronizado.
    Registra a exceção com contexto completo e stack trace.
    
    Args:
        request: Objeto Request do FastAPI
        exc: Exceção de conexão
    
    Returns:
        JSONResponse: Resposta com código de status HTTP 503
    
    Valida: Requisitos 5.2, 5.5
    
    ---
    English:
    Global handler for ConnectionError.
    
    Returns HTTP 503 Service Unavailable with standardized error response format.
    Logs the exception with full context and stack trace.
    
    Args:
        request: The FastAPI request object
        exc: The connection exception
    
    Returns:
        JSONResponse with HTTP 503 status code
    
    Validates: Requirements 5.2, 5.5
    """
    error_message = f"Connection failed: {str(exc)}"
    
    # Log exception with full context and stack trace
    logger.error(
        "Connection error occurred",
        extra={
            "error_code": "CONNECTION_FAILED",
            "error_message": error_message,
            "path": request.url.path,
            "method": request.method,
            "client_host": request.client.host if request.client else None,
        },
        exc_info=True
    )
    
    return JSONResponse(
        status_code=503,
        content={
            "success": False,
            "error": {
                "code": "CONNECTION_FAILED",
                "message": error_message
            }
        }
    )


@app.exception_handler(ValueError)
async def validation_exception_handler(request: Request, exc: ValueError):
    """
    Handler global para ValueError (erros de validação).
    
    Retorna HTTP 422 Unprocessable Entity com formato de resposta de erro padronizado.
    Registra a exceção com contexto completo e stack trace.
    
    Nota: Erros de validação do Pydantic são tratados separadamente pelo FastAPI,
    mas este handler captura exceções ValueError levantadas na lógica de negócio.
    
    Args:
        request: Objeto Request do FastAPI
        exc: Exceção de validação
    
    Returns:
        JSONResponse: Resposta com código de status HTTP 422
    
    Valida: Requisitos 5.2, 5.5
    
    ---
    English:
    Global handler for ValueError (validation errors).
    
    Returns HTTP 422 Unprocessable Entity with standardized error response format.
    Logs the exception with full context and stack trace.
    
    Note: Pydantic validation errors are handled separately by FastAPI,
    but this handler catches ValueError exceptions raised in business logic.
    
    Args:
        request: The FastAPI request object
        exc: The validation exception
    
    Returns:
        JSONResponse with HTTP 422 status code
    
    Validates: Requirements 5.2, 5.5
    """
    error_message = f"Validation error: {str(exc)}"
    
    # Log exception with full context and stack trace
    logger.error(
        "Validation error occurred",
        extra={
            "error_code": "VALIDATION_ERROR",
            "error_message": error_message,
            "path": request.url.path,
            "method": request.method,
            "client_host": request.client.host if request.client else None,
        },
        exc_info=True
    )
    
    return JSONResponse(
        status_code=422,
        content={
            "success": False,
            "error": {
                "code": "VALIDATION_ERROR",
                "message": error_message
            }
        }
    )


@app.exception_handler(Exception)
async def generic_exception_handler(request: Request, exc: Exception):
    """
    Handler global para todas as exceções não tratadas.
    
    Retorna HTTP 500 Internal Server Error com formato de resposta de erro padronizado.
    Registra a exceção com contexto completo e stack trace.
    
    Este é o handler catch-all que garante que nenhuma exceção fique sem tratamento
    e que todos os erros sigam o formato de resposta padronizado.
    
    Args:
        request: Objeto Request do FastAPI
        exc: Exceção não tratada
    
    Returns:
        JSONResponse: Resposta com código de status HTTP 500
    
    Valida: Requisitos 5.2, 5.5
    
    ---
    English:
    Global handler for all unhandled exceptions.
    
    Returns HTTP 500 Internal Server Error with standardized error response format.
    Logs the exception with full context and stack trace.
    
    This is the catch-all handler that ensures no exception goes unhandled
    and all errors follow the standardized response format.
    
    Args:
        request: The FastAPI request object
        exc: The unhandled exception
    
    Returns:
        JSONResponse with HTTP 500 status code
    
    Validates: Requirements 5.2, 5.5
    """
    error_message = f"An unexpected error occurred: {str(exc)}"
    
    # Log exception with full context and stack trace
    logger.error(
        "Unexpected exception occurred",
        extra={
            "error_code": "INTERNAL_ERROR",
            "error_message": str(exc),
            "exception_type": type(exc).__name__,
            "path": request.url.path,
            "method": request.method,
            "client_host": request.client.host if request.client else None,
        },
        exc_info=True
    )
    
    return JSONResponse(
        status_code=500,
        content={
            "success": False,
            "error": {
                "code": "INTERNAL_ERROR",
                "message": error_message
            }
        }
    )





def get_uptime_seconds() -> int:
    """
    Calcula o tempo de atividade da aplicação em segundos.
    
    Returns:
        int: Número de segundos desde que a aplicação foi iniciada
    
    ---
    English:
    Calculate application uptime in seconds.
    
    Returns:
        Number of seconds since application started
    """
    return int(time.time() - app_start_time)


# Endpoints / API Endpoints

@app.get("/devices", response_model=DeviceList, tags=["Device"])
async def get_devices() -> DeviceList:
    """
    Retorna lista de identificadores de dispositivos.
    
    Este endpoint retorna todos os identificadores de dispositivos disponíveis
    no sistema. É usado pelo Backend C# para obter a lista de dispositivos
    que podem ser gerenciados.
    
    Returns:
        DeviceList: Lista com identificadores de todos os dispositivos
    
    Valida: Requisitos 3.1, 3.2, 3.4
    
    ---
    English:
    Returns list of device identifiers.
    
    This endpoint returns all available device identifiers in the system.
    Used by C# Backend to get the list of manageable devices.
    
    Returns:
        DeviceList with all device identifiers
    
    Validates: Requirements 3.1, 3.2, 3.4
    """
    logger.info("Fetching device list")
    identifiers = get_all_device_identifiers()
    logger.info(f"Returning {len(identifiers)} devices")
    return DeviceList(identifiers=identifiers, summaries=[
        get_device_by_id(i).model_copy(update={"commands":[], "simulated":config.use_mock})
        for i in identifiers
    ])


@app.get("/devices/{device_id}", response_model=Device, tags=["Device"])
async def get_device_by_id_endpoint(device_id: str) -> Device:
    """
    Retorna detalhes completos de um dispositivo.
    
    Este endpoint retorna todos os metadados de um dispositivo específico,
    incluindo descrição, fabricante, URL e lista de comandos disponíveis
    com seus parâmetros.
    
    Args:
        device_id: Identificador único do dispositivo
    
    Returns:
        Device: Objeto com todos os detalhes do dispositivo
    
    Raises:
        HTTPException: 404 se o dispositivo não for encontrado
    
    Valida: Requisitos 4.1, 4.2, 4.3, 4.4, 4.5, 4.6
    
    ---
    English:
    Returns complete device details.
    
    This endpoint returns all metadata for a specific device,
    including description, manufacturer, URL, and list of available
    commands with their parameters.
    
    Args:
        device_id: Unique device identifier
    
    Returns:
        Device object with all device details
    
    Raises:
        HTTPException: 404 if device not found
    
    Validates: Requirements 4.1, 4.2, 4.3, 4.4, 4.5, 4.6
    """
    logger.info(f"Fetching device details for {device_id}")
    
    device = get_device_by_id(device_id)
    
    if device is None:
        logger.warning(f"Device {device_id} not found")
        from fastapi import HTTPException
        raise HTTPException(
            status_code=404,
            detail=f"Device {device_id} not found"
        )
    
    logger.info(f"Returning device details for {device_id}")
    return device.model_copy(update={"simulated": config.use_mock})


@app.get("/health", response_model=HealthResponse, tags=["Health"])
async def health_check() -> HealthResponse:
    """
    Endpoint de verificação de saúde.
    
    Retorna o status de saúde do serviço incluindo tempo de atividade e configuração.
    Este endpoint não realiza conexões externas ou operações pesadas e deve
    responder em menos de 100ms.
    
    Returns:
        HealthResponse: Resposta com nome do serviço, versão, tempo de atividade
                       e status do modo mock
    
    Valida: Requisitos 1.1, 9.1, 9.2, 9.3, 9.5
    
    ---
    English:
    Health check endpoint.
    
    Returns service health status including uptime and configuration.
    This endpoint performs no external connections or heavy operations
    and should respond in less than 100ms.
    
    Returns:
        HealthResponse with service name, version, uptime, and mock_mode status
    
    Validates: Requirements 1.1, 9.1, 9.2, 9.3, 9.5
    """
    return HealthResponse(
        service=config.service_name,
        version=config.service_version,
        status="healthy",
        uptime_seconds=get_uptime_seconds(),
        mock_mode=config.use_mock,
    )


@app.post("/device/execute", response_model=CommandResponse, tags=["Device"])
@limiter.limit(config.rate_limit)
async def execute_command(
    request: Request,
    body: CommandRequest,
    device_service: Annotated[DeviceService, Depends(get_device_service)]
) -> CommandResponse:
    """
    Executa um comando em um dispositivo IoT.
    
    Este endpoint aceita uma requisição de comando, valida usando Pydantic,
    e encaminha para a implementação apropriada do serviço de dispositivo
    (mock ou TCP real). A resposta inclui os dados de resposta do dispositivo
    e informações de tempo de execução.
    
    Exceções são tratadas por handlers globais para consistência em toda a aplicação.
    
    Args:
        request: Objeto Request do FastAPI (para limitação de taxa)
        body: CommandRequest com device_id, command e parameters
        device_service: Instância injetada do DeviceService
    
    Returns:
        CommandResponse: Resposta com status de sucesso, dados de resposta do
                        dispositivo e tempo de execução
    
    Raises:
        ConnectionError: Falha na conexão com dispositivo (tratado por handler global → HTTP 503)
        asyncio.TimeoutError: Timeout na execução do comando (tratado por handler global → HTTP 504)
        ValueError: Erro de validação (tratado por handler global → HTTP 422)
        Exception: Erro interno inesperado (tratado por handler global → HTTP 500)
    
    Valida: Requisitos 1.2, 10.1, 10.2, 10.3, 5.4
    
    ---
    English:
    Executes a command on an IoT device.
    
    This endpoint accepts a command request, validates it using Pydantic,
    and forwards it to the appropriate device service implementation
    (mock or real TCP). The response includes the device's response data
    and execution timing information.
    
    Exceptions are handled by global exception handlers for application-wide consistency.
    
    Args:
        request: FastAPI Request object (for rate limiting)
        body: CommandRequest with device_id, command, and parameters
        device_service: Injected DeviceService instance
    
    Returns:
        CommandResponse with success status, device response data, and execution time
    
    Raises:
        ConnectionError: Device connection failed (handled by global handler → HTTP 503)
        asyncio.TimeoutError: Command execution timeout (handled by global handler → HTTP 504)
        ValueError: Validation error (handled by global handler → HTTP 422)
        Exception: Unexpected internal error (handled by global handler → HTTP 500)
    
    Validates: Requirements 1.2, 10.1, 10.2, 10.3, 5.4
    """
    # Log incoming request
    logger.info(
        "Received execute command request",
        extra={
            "device_id": body.device_id,
            "command": body.command,
        }
    )
    
    # Execute command via DeviceService
    # Exceptions will be caught by global exception handlers
    result = await device_service.execute_command(
        device_id=body.device_id,
        command=body.command,
        parameters=validate_command(body.device_id,body.command,body.parameters),
        host=None,
        port=None
    )
    
    # Extract execution time from result
    execution_time_ms = result.pop("execution_time_ms", None)
    
    # Build successful response
    response = CommandResponse(
        success=True,
        data=result,
        error=None,
        execution_time_ms=execution_time_ms
    )
    
    # Log successful response
    logger.info(
        "Command executed successfully",
        extra={
            "device_id": body.device_id,
            "command": body.command,
            "execution_time_ms": execution_time_ms,
        }
    )
    
    return response


@app.post("/device/validate", response_model=ValidationResponse, tags=["Device"])
@limiter.limit(config.rate_limit)
async def validate_connection(
    request: Request,
    body: ValidationRequest,
    device_service: Annotated[DeviceService, Depends(get_device_service)]
) -> ValidationResponse:
    """
    Valida a conectividade com um dispositivo IoT.
    
    Este endpoint aceita uma requisição de validação com device_id e informações
    opcionais de host/port, tenta estabelecer uma conexão com o dispositivo,
    e retorna o status de conectividade junto com métricas de tempo de resposta.
    
    A validação é concluída em até 5 segundos e trata falhas de conexão
    graciosamente retornando connected=false ao invés de levantar exceções.
    
    Args:
        request: Objeto Request do FastAPI (para limitação de taxa)
        body: ValidationRequest com device_id e host/port opcionais
        device_service: Instância injetada do DeviceService
    
    Returns:
        ValidationResponse: Resposta com status de conectividade e tempo de resposta
    
    Raises:
        asyncio.TimeoutError: Timeout na validação (tratado graciosamente, retorna connected=false)
        Exception: Erro interno inesperado (tratado por handler global → HTTP 500)
    
    Valida: Requisitos 1.3, 11.1, 11.2, 11.3, 11.4
    
    ---
    English:
    Validates connectivity to an IoT device.
    
    This endpoint accepts a validation request with device_id and optional
    host/port information, attempts to establish a connection to the device,
    and returns the connectivity status along with response time metrics.
    
    The validation completes within 5 seconds and handles connection failures
    gracefully by returning connected=false rather than raising exceptions.
    
    Args:
        request: FastAPI Request object (for rate limiting)
        body: ValidationRequest with device_id and optional host/port
        device_service: Injected DeviceService instance
    
    Returns:
        ValidationResponse with connectivity status and response time
    
    Raises:
        asyncio.TimeoutError: Validation timeout (handled gracefully, returns connected=false)
        Exception: Unexpected internal error (handled by global handler → HTTP 500)
    
    Validates: Requirements 1.3, 11.1, 11.2, 11.3, 11.4
    """
    # Log incoming validation request
    logger.info(
        "Received validate connection request",
        extra={
            "device_id": body.device_id,
        }
    )
    
    try:
        # Never forward a request destination to the transport.
        # In a real implementation, these would be looked up from a device registry
        host = None
        port = None
        
        # Validate connection with 5 second timeout
        result = await asyncio.wait_for(
            device_service.validate_connection(
                device_id=body.device_id,
                host=host,
                port=port
            ),
            timeout=5.0
        )
        
        # Build response from result
        response = ValidationResponse(
            device_id=result["device_id"],
            connected=result["connected"],
            response_time_ms=result.get("response_time_ms"),
            error=result.get("error")
        )
        
        # Log validation result
        logger.info(
            "Connection validation completed",
            extra={
                "device_id": body.device_id,
                "connected": result["connected"],
                "response_time_ms": result.get("response_time_ms"),
            }
        )
        
        return response
        
    except asyncio.TimeoutError:
        # Handle validation timeout (5 seconds)
        # This is NOT an error - return a graceful failure response
        logger.warning(
            "Connection validation timeout",
            extra={
                "device_id": body.device_id,
                "timeout_seconds": 5,
            }
        )
        
        # Return failure response (not an HTTP error)
        return ValidationResponse(
            device_id=body.device_id,
            connected=False,
            response_time_ms=None,
            error="Validation timeout after 5 seconds"
        )


# Log application initialization
logger.info(
    "FastAPI application initialized",
    extra={
        "title": "Device Agent API",
        "version": config.service_version,
        "mock_mode": config.use_mock,
    }
)
