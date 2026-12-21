#pragma once
#include "Core/Types.h"

namespace cge
{
    /**
     * Represents a 2-dimensional size with a Width and Height.
     * @tparam T A numeric type.
     */
    template<typename T>
    struct Size
    {
        /**
         * The width.
         */
        T Width;

        /**
         * The height.
         */
        T Height;

        /**
         * Constructs a Size from a width and height.
         * @param width The width.
         * @param height The height.
         */
        Size(T width, T height) : Width(width), Height(height) {}

        /**
         * Constructs a Size from a scalar value.
         * @param wh The scalar value to apply to the width and height.
         */
        explicit Size(T wh) : Width(wh), Height(wh) {}

        /**
         * Constructs an empty Size.
         */
        Size() : Width(0), Height(0) {}
    };
    
    using Sizeu = Size<u32>;
    using Sizei = Size<i32>;
    using Sizef = Size<f32>;
    using Sized = Size<f64>;
}
