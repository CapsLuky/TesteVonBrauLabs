using Core.Common;
﻿using Core.DeviceIot.Models;
using Core.DeviceIot.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

/// <summary>
/// Define os endpoints da API para gerenciamento de dispositivos IoT.
/// </summary>
public static class DeviceIotEndpoints
{
     /// <summary>
     /// Mapeia todos os endpoints relacionados a dispositivos IoT no roteador da aplicação.
     /// </summary>
     /// <param name="endpoints">Construtor de rotas de endpoints.</param>
     /// <returns>O construtor de rotas atualizado com os endpoints de dispositivos.</returns>
     public static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
        {
            var devices = endpoints.MapGroup("/api/device")
                .WithTags("Devices")
                .RequireAuthorization(); // JWT Bearer authentication configured in Program.cs

            devices.MapGet("", GetDevices)
                .WithName("GetDevices")
                .WithSummary("List device identifiers and summaries")
                .Produces<Result<DeviceList>>(200)
                .Produces(401);

            devices.MapPost("", CreateDevice)
                .WithName("CreateDevice")
                .WithSummary("Create device (unsupported in demo)")
                .Produces(201)
                .ProducesValidationProblem();

            devices.MapGet("/{id}", GetDeviceById)
                .WithName("GetDeviceById")
                .WithSummary("Get device and command schema")
                .Produces<Result<Device>>(200)
                .Produces(404);

            devices.MapPost("/{id}/execute-command", ExecuteCommand)
                .WithName("ExecuteCommand")
                .WithSummary("Run a validated command")
                .Produces<Result<CommandExecutionResult>>(200)
                .Produces(400)
                .Produces(404);

            devices.MapPut("/{id}", UpdateDevice)
                .WithName("UpdateDevice")
                .WithSummary("Update device (unsupported in demo)")
                .Produces<Result<Device>>(200)
                .Produces(401)
                .Produces(404);

            devices.MapDelete("/{id}", DeleteDevice)
                .WithName("DeleteDevice")
                .WithSummary("Delete device (unsupported in demo)")
                .Produces<Result<Device>>(200)
                .Produces(401)
                .Produces(404);

            return endpoints;
        }


        /// <summary>
        /// Obtém a lista de todos os dispositivos cadastrados na plataforma.
        /// </summary>
        /// <param name="deviceService">Serviço de gerenciamento de dispositivos.</param>
        /// <param name="logger">Logger para registro de eventos.</param>
        /// <param name="cancellationToken">Token de cancelamento da operação.</param>
        /// <returns>Lista de identificadores de dispositivos ou erro.</returns>
        private static async Task<IResult> GetDevices(
            [FromServices] IDeviceService deviceService,
            [FromServices] ILogger<DeviceEndpointsLoggerMarker> logger,
            CancellationToken cancellationToken)
        {
            try
            {
                var result = await deviceService.GetAllDevicesAsync(cancellationToken);
                
                if (!result.IsSuccess)
                {
                    var firstError = result.Errors.FirstOrDefault();
                    
                    // Return appropriate HTTP status code based on error type
                    if (firstError?.Code == "TIMEOUT")
                    {
                        return Results.Json(result, statusCode: 504); // Gateway Timeout
                    }
                    
                    if (firstError?.Code == "NETWORK_ERROR")
                    {
                        return Results.Json(result, statusCode: 503); // Service Unavailable
                    }
                    
                    return Results.BadRequest(result);
                }
                
                return Results.Ok(result);
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("Requisição de listagem de dispositivos foi cancelada");
                return Results.StatusCode(499);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Device list unavailable");
                return Results.Problem(
                    title: "Internal server error",
                    detail: "Device list unavailable",
                    statusCode: 500);
            }
        }

        /// <summary>
        /// Cria um novo dispositivo na plataforma.
        /// </summary>
        /// <param name="device">Dados do dispositivo a ser criado.</param>
        /// <param name="deviceService">Serviço de gerenciamento de dispositivos.</param>
        /// <param name="logger">Logger para registro de eventos.</param>
        /// <param name="httpContext">Contexto HTTP da requisição.</param>
        /// <param name="cancellationToken">Token de cancelamento da operação.</param>
        /// <returns>Dispositivo criado com cabeçalho Location ou erro.</returns>
        private static async Task<IResult> CreateDevice(
            [FromBody] Device device,
            [FromServices] IDeviceService deviceService,
            [FromServices] ILogger<DeviceEndpointsLoggerMarker> logger,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            try
            {
                var result = await deviceService.CreateDeviceAsync(device, cancellationToken);

                if (!result.IsSuccess)
                {
                    return Results.BadRequest(result);
                }

                var identifier = result.Value?.Identifier;
                var locationUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/api/device/{identifier}";

                return Results.Created(locationUrl, result);
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("Requisição de criação de dispositivo foi cancelada");
                return Results.StatusCode(499);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Device creation failed");
                return Results.Problem(
                    title: "Internal server error",
                    detail: "Device creation failed",
                    statusCode: 500);
            }
        }

        /// <summary>
        /// Obtém os detalhes de um dispositivo específico pelo seu identificador.
        /// </summary>
        /// <param name="id">Identificador único do dispositivo.</param>
        /// <param name="deviceService">Serviço de gerenciamento de dispositivos.</param>
        /// <param name="logger">Logger para registro de eventos.</param>
        /// <param name="cancellationToken">Token de cancelamento da operação.</param>
        /// <returns>Detalhes do dispositivo ou erro 404 se não encontrado.</returns>
        private static async Task<IResult> GetDeviceById(
            [FromRoute] string id,
            [FromServices] IDeviceService deviceService,
            [FromServices] ILogger<DeviceEndpointsLoggerMarker> logger,
            CancellationToken cancellationToken)
        {
            try
            {
                var result = await deviceService.GetDeviceByIdAsync(id, cancellationToken);

                if (!result.IsSuccess)
                {
                    var firstError = result.Errors.FirstOrDefault();
                    
                    if (firstError?.Code == "DEVICE_NOT_FOUND")
                    {
                        return Results.NotFound(result);
                    }
                    
                    if (firstError?.Code == "TIMEOUT")
                    {
                        return Results.Json(result, statusCode: 504); // Gateway Timeout
                    }
                    
                    if (firstError?.Code == "NETWORK_ERROR")
                    {
                        return Results.Json(result, statusCode: 503); // Service Unavailable
                    }
                    
                    return Results.BadRequest(result);
                }

                return Results.Ok(result);
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("Requisição de busca de dispositivo {DeviceId} foi cancelada", id);
                return Results.StatusCode(499);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Device lookup failed {DeviceId}", id);
                return Results.Problem(
                    title: "Internal server error",
                    detail: "Device lookup failed",
                    statusCode: 500);
            }
        }

        /// <summary>
        /// Atualiza os dados de um dispositivo existente.
        /// </summary>
        /// <param name="id">Identificador único do dispositivo a ser atualizado.</param>
        /// <param name="device">Novos dados do dispositivo.</param>
        /// <param name="deviceService">Serviço de gerenciamento de dispositivos.</param>
        /// <param name="logger">Logger para registro de eventos.</param>
        /// <param name="httpContext">Contexto HTTP da requisição.</param>
        /// <param name="cancellationToken">Token de cancelamento da operação.</param>
        /// <returns>Dispositivo atualizado ou erro 404 se não encontrado.</returns>
        private static async Task<IResult> UpdateDevice(
            [FromRoute] string id,
            [FromBody] Device device,
            [FromServices] IDeviceService deviceService,
            [FromServices] ILogger<DeviceEndpointsLoggerMarker> logger,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            try
            {
                var userId = httpContext.User.Identity?.Name;

                var result = await deviceService.UpdateDeviceAsync(id, device, userId, cancellationToken);

                if (!result.IsSuccess)
                {
                    var firstError = result.Errors.FirstOrDefault();
                    if (firstError?.Code == "DEVICE_NOT_FOUND")
                    {
                        return Results.NotFound(result);
                    }
                    return Results.BadRequest(result);
                }

                return Results.Ok(result);
            }
            catch (UnauthorizedAccessException)
            {
                logger.LogWarning("Tentativa não autorizada de atualizar dispositivo {DeviceId}", id);
                return Results.Unauthorized();
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("Requisição de atualização de dispositivo {DeviceId} foi cancelada", id);
                return Results.StatusCode(499);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Device update failed {DeviceId}", id);
                return Results.Problem(
                    title: "Internal server error",
                    detail: "Device update failed",
                    statusCode: 500);
            }
        }

        /// <summary>
        /// Remove um dispositivo da plataforma.
        /// </summary>
        /// <param name="id">Identificador único do dispositivo a ser removido.</param>
        /// <param name="deviceService">Serviço de gerenciamento de dispositivos.</param>
        /// <param name="logger">Logger para registro de eventos.</param>
        /// <param name="httpContext">Contexto HTTP da requisição.</param>
        /// <param name="cancellationToken">Token de cancelamento da operação.</param>
        /// <returns>Dispositivo removido ou erro 404 se não encontrado.</returns>
        private static async Task<IResult> DeleteDevice(
            [FromRoute] string id,
            [FromServices] IDeviceService deviceService,
            [FromServices] ILogger<DeviceEndpointsLoggerMarker> logger,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            try
            {
                var userId = httpContext.User.Identity?.Name;

                var result = await deviceService.DeleteDeviceAsync(id, userId, cancellationToken);

                if (!result.IsSuccess)
                {
                    var firstError = result.Errors.FirstOrDefault();
                    if (firstError?.Code == "DEVICE_NOT_FOUND")
                    {
                        return Results.NotFound(result);
                    }
                    return Results.BadRequest(result);
                }

                return Results.Ok(result);
            }
            catch (UnauthorizedAccessException)
            {
                logger.LogWarning("Tentativa não autorizada de deletar dispositivo {DeviceId}", id);
                return Results.Unauthorized();
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("Requisição de deleção de dispositivo {DeviceId} foi cancelada", id);
                return Results.StatusCode(499);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Device deletion failed {DeviceId}", id);
                return Results.Problem(
                    title: "Internal server error",
                    detail: "Device deletion failed",
                    statusCode: 500);
            }
        }

        /// <summary>
        /// Executa um comando em um dispositivo IoT.
        /// </summary>
        /// <param name="id">Identificador único do dispositivo.</param>
        /// <param name="request">Requisição contendo o nome do comando e seus parâmetros.</param>
        /// <param name="deviceService">Serviço de gerenciamento de dispositivos.</param>
        /// <param name="logger">Logger para registro de eventos.</param>
        /// <param name="cancellationToken">Token de cancelamento da operação.</param>
        /// <returns>Resultado da execução do comando ou erro.</returns>
        private static async Task<IResult> ExecuteCommand(
            [FromRoute] string id,
            [FromBody] CommandExecutionRequest request,
            [FromServices] IDeviceService deviceService,
            [FromServices] ILogger<DeviceEndpointsLoggerMarker> logger,
            CancellationToken cancellationToken)
        {
            try
            {
                if (!string.IsNullOrEmpty(request.DeviceId) && request.DeviceId != id)
                    return Results.BadRequest(Result<CommandExecutionResult>.Fail([new(ErrorCodes.ValidationError, "Device ID mismatch")]));
                var result = await deviceService.ExecuteCommandAsync(
                    id,
                    request.Command,
                    request.Parameters,
                    cancellationToken);

                if (!result.IsSuccess)
                {
                    var firstError = result.Errors.FirstOrDefault();

                    if (firstError?.Code == "DEVICE_NOT_FOUND")
                    {
                        return Results.NotFound(result);
                    }

                    if (firstError?.Code == "COMMAND_NOT_FOUND" || firstError?.Code == "MISSING_PARAMETERS")
                    {
                        return Results.BadRequest(result);
                    }
                    
                    if (firstError?.Code == "TIMEOUT")
                    {
                        return Results.Json(result, statusCode: 504); // Gateway Timeout
                    }
                    
                    if (firstError?.Code == "NETWORK_ERROR")
                    {
                        return Results.Json(result, statusCode: 503); // Service Unavailable
                    }

                    return Results.BadRequest(result);
                }

                return Results.Ok(result);
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("Requisição de execução de comando no dispositivo {DeviceId} foi cancelada", id);
                return Results.StatusCode(499);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Command execution failed {DeviceId}", id);
                return Results.Problem(
                    title: "Internal server error",
                    detail: "Command execution failed",
                    statusCode: 500);
            }
        }
}

/// <summary>
/// Classe marcadora utilizada para tipagem do logger dos endpoints de dispositivos.
/// </summary>
public class DeviceEndpointsLoggerMarker { }