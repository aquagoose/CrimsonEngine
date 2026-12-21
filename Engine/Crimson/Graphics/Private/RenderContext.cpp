#include "RenderContext.h"
#include "SDLUtils.h"

#include "Core/Logger.h"

namespace cge::impl
{
    RenderContext::RenderContext(SDL_Window* window) : Window(window)
    {
        SDL_PropertiesID createProps = SDL_CreateProperties();
        SDL_SetBooleanProperty(createProps, SDL_PROP_GPU_DEVICE_CREATE_SHADERS_SPIRV_BOOLEAN, true);
        SDL_SetBooleanProperty(createProps, SDL_PROP_GPU_DEVICE_CREATE_SHADERS_DXIL_BOOLEAN, true);
        SDL_SetBooleanProperty(createProps, SDL_PROP_GPU_DEVICE_CREATE_SHADERS_MSL_BOOLEAN, true);
        
#ifndef NDEBUG
        SDL_SetBooleanProperty(createProps, SDL_PROP_GPU_DEVICE_CREATE_DEBUGMODE_BOOLEAN, true);
#endif
        
        CGE_TRACE("Creating device.");
        Device = SDL_CreateGPUDeviceWithProperties(createProps);
        CGE_SDL_CHECK(Device, "Create device");
        SDL_DestroyProperties(createProps);
        
        CGE_TRACE("Claiming window for device.");
        CGE_SDL_CHECK(SDL_ClaimWindowForGPUDevice(Device, Window), "Claim window for device");
        
        SDL_PropertiesID deviceProps = SDL_GetGPUDeviceProperties(Device);
        CGE_INFO("Backend: {}", SDL_GetGPUDeviceDriver(Device));
        CGE_INFO("Device: {}", SDL_GetStringProperty(deviceProps, SDL_PROP_GPU_DEVICE_NAME_STRING, "unknown"));
        CGE_INFO("Driver: {}", SDL_GetStringProperty(deviceProps, SDL_PROP_GPU_DEVICE_DRIVER_INFO_STRING, "unknown"));
        SDL_DestroyProperties(deviceProps);
    }

    RenderContext::~RenderContext()
    {
        CGE_TRACE("Releasing window from device.")
        SDL_ReleaseWindowFromGPUDevice(Device, Window);
        CGE_TRACE("Destroying device.");
        SDL_DestroyGPUDevice(Device);
    }
}
