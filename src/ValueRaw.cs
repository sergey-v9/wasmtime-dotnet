using System;
using System.Reflection;
using System.Runtime.InteropServices;
#if NET5_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
#endif

namespace Wasmtime
{
    [StructLayout(LayoutKind.Explicit)]
    internal unsafe struct ValueRaw
    {
        [FieldOffset(0)]
        public int i32;

        [FieldOffset(0)]
        public long i64;

        [FieldOffset(0)]
        public float f32;

        [FieldOffset(0)]
        public double f64;

        [FieldOffset(0)]
        public V128 v128;

        [FieldOffset(0)]
        public uint anyref;

        [FieldOffset(0)]
        public uint externref;

        [FieldOffset(0)]
        public IntPtr funcref;

        public static IValueRawConverter<T> Converter<T>()
        {
            // Ensure we are on a little endian system. For big endian, we would need
            // separate converters since the value layout of the native wasmtime_val_raw_t
            // is always little endian, regardless of the host architecture.
            if (!BitConverter.IsLittleEndian)
            {
                throw new PlatformNotSupportedException("Big endian systems are currently not supported for raw values.");
            }

            if (typeof(T).IsTupleType())
            {
                var args = typeof(T).GetGenericArguments();

                if (args.Length < 2 || args.Length > 4)
                {
                    throw new InvalidOperationException($"Cannot convert tuple with {args.Length} elements");
                }

#if NET5_0_OR_GREATER
                // The generic converters cannot be instantiated at run time without dynamic code (native AOT).
                if (!RuntimeFeature.IsDynamicCodeSupported)
                {
                    return new ReflectionTupleValueRawConverter<T>(args);
                }
#endif

                return TupleConverter<T>(args);
            }

            if (typeof(T) == typeof(int))
            {
                return (IValueRawConverter<T>)Int32ValueRawConverter.Instance;
            }

            if (typeof(T) == typeof(long))
            {
                return (IValueRawConverter<T>)Int64ValueRawConverter.Instance;
            }

            if (typeof(T) == typeof(float))
            {
                return (IValueRawConverter<T>)Float32ValueRawConverter.Instance;
            }

            if (typeof(T) == typeof(double))
            {
                return (IValueRawConverter<T>)Float64ValueRawConverter.Instance;
            }

            if (typeof(T) == typeof(Function))
            {
                return (IValueRawConverter<T>)FuncRefValueRawConverter.Instance;
            }

            if (typeof(T) == typeof(V128))
            {
                return (IValueRawConverter<T>)V128ValueRawConverter.Instance;
            }

            if (!typeof(T).IsValueType)
            {
                return GenericValueRawConverter<T>.Instance;
            }

            throw new InvalidOperationException($"Cannot convert type '{typeof(T).Name}' into a WASM parameter type");
        }

#if NET5_0_OR_GREATER
        [RequiresDynamicCode("Creating converter instances for tuple types requires runtime code generation which is not supported with AOT compilation.")]
        [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2075:DynamicallyAccessedMembers",
            Justification = "The tuple converters are referenced here, so their Instance fields are preserved.")]
#endif
        private static IValueRawConverter<T> TupleConverter<T>(Type[] args)
        {
            var converter = (args.Length) switch
            {
                2 => typeof(Tuple2ValueRawConverter<,>),
                3 => typeof(Tuple3ValueRawConverter<,,>),
                _ => typeof(Tuple4ValueRawConverter<,,,>),
            };

            var instance = converter.MakeGenericType(args).GetField("Instance", BindingFlags.Public | BindingFlags.Static);

            return (IValueRawConverter<T>)instance!.GetValue(null)!;
        }

        public static object? Unbox(Type type, StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            if (type == typeof(int))
            {
                return valueRaw.i32;
            }

            if (type == typeof(long))
            {
                return valueRaw.i64;
            }

            if (type == typeof(float))
            {
                return valueRaw.f32;
            }

            if (type == typeof(double))
            {
                return valueRaw.f64;
            }

            if (type == typeof(V128))
            {
                return valueRaw.v128;
            }

            if (type == typeof(Function))
            {
                return FuncRefValueRawConverter.Instance.Unbox(storeContext, store, valueRaw);
            }

            if (!type.IsValueType)
            {
                return GenericValueRawConverter<object>.Instance.Unbox(storeContext, store, valueRaw);
            }

            throw new InvalidOperationException($"Cannot convert type '{type.Name}' into a WASM parameter type");
        }

        public static void Box(Type type, StoreContext storeContext, Store store, ref ValueRaw valueRaw, object? value)
        {
            if (type == typeof(int))
            {
                Int32ValueRawConverter.Instance.Box(storeContext, store, ref valueRaw, (int)value!);
            }
            else if (type == typeof(long))
            {
                Int64ValueRawConverter.Instance.Box(storeContext, store, ref valueRaw, (long)value!);
            }
            else if (type == typeof(float))
            {
                Float32ValueRawConverter.Instance.Box(storeContext, store, ref valueRaw, (float)value!);
            }
            else if (type == typeof(double))
            {
                Float64ValueRawConverter.Instance.Box(storeContext, store, ref valueRaw, (double)value!);
            }
            else if (type == typeof(V128))
            {
                V128ValueRawConverter.Instance.Box(storeContext, store, ref valueRaw, (V128)value!);
            }
            else if (type == typeof(Function))
            {
                FuncRefValueRawConverter.Instance.Box(storeContext, store, ref valueRaw, (Function?)value);
            }
            else if (!type.IsValueType)
            {
                GenericValueRawConverter<object?>.Instance.Box(storeContext, store, ref valueRaw, value);
            }
            else
            {
                throw new InvalidOperationException($"Cannot convert type '{type.Name}' into a WASM parameter type");
            }
        }
    }

    internal interface IValueRawConverter<T>
    {
        T? Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw);

        void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, T value);
    }

    internal class Int32ValueRawConverter : IValueRawConverter<int>
    {
        public static readonly Int32ValueRawConverter Instance = new();

        private Int32ValueRawConverter()
        {
        }

        public int Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            return valueRaw.i32;
        }

        public void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, int value)
        {
            // Note: We set the i64 instead of the i32 field here using a zero-extended
            // version of `value`, to ensure the first 64 bits are always initialized.
            // This ensures we match the behavior of the Rust 'ValRaw' constructor
            // that does the same.
            // See: https://github.com/bytecodealliance/wasmtime/blob/7a6fbe08987a7cb43c7e2a78ba5482bec8ab3c2a/crates/runtime/src/vmcontext.rs#L982-L993
            valueRaw.i64 = unchecked((uint)value);
        }
    }

    internal class Int64ValueRawConverter : IValueRawConverter<long>
    {
        public static readonly Int64ValueRawConverter Instance = new();

        private Int64ValueRawConverter()
        {
        }

        public long Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            return valueRaw.i64;
        }

        public void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, long value)
        {
            valueRaw.i64 = value;
        }
    }

    internal class Float32ValueRawConverter : IValueRawConverter<float>
    {
        public static readonly Float32ValueRawConverter Instance = new();

        private Float32ValueRawConverter()
        {
        }

        public float Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            return valueRaw.f32;
        }

        public void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, float value)
        {
            // See comments in Int32ValueRawConverter for why we set the i64 field.
            valueRaw.i64 = unchecked((uint)Extensions.SingleToInt32Bits(value));
        }
    }

    internal class Float64ValueRawConverter : IValueRawConverter<double>
    {
        public static readonly Float64ValueRawConverter Instance = new();

        private Float64ValueRawConverter()
        {
        }

        public double Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            return valueRaw.f64;
        }

        public void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, double value)
        {
            valueRaw.f64 = value;
        }
    }

    internal class V128ValueRawConverter : IValueRawConverter<V128>
    {
        public static readonly V128ValueRawConverter Instance = new();

        private V128ValueRawConverter()
        {
        }

        public unsafe V128 Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            return valueRaw.v128;
        }

        public unsafe void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, V128 value)
        {
            valueRaw.v128 = value;
        }
    }

    internal class FuncRefValueRawConverter : IValueRawConverter<Function>
    {
        public static readonly FuncRefValueRawConverter Instance = new();

        private FuncRefValueRawConverter()
        {
        }

        public Function Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            var funcref = default(ExternFunc);

            if (valueRaw.funcref != IntPtr.Zero)
            {
                Function.Native.wasmtime_func_from_raw(storeContext.handle, valueRaw.funcref, out funcref);
            }

            return store.GetCachedExtern(funcref);
        }

        public void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, Function? value)
        {
            IntPtr funcrefPtr = IntPtr.Zero;

            if (value?.IsNull is false)
            {
                // It is only allowed to return functions whose store context is the same as
                // the one we are being called from, so we need to verify this.
                var valueStoreContext = value.store!.Context;

                if (valueStoreContext.handle != storeContext.handle)
                {
                    throw new InvalidOperationException("Returning a Function is only allowed when it belongs to the current store.");
                }

                funcrefPtr = Function.Native.wasmtime_func_to_raw(storeContext.handle, value.func);
            }

            valueRaw.funcref = funcrefPtr;
        }
    }

    internal class GenericValueRawConverter<T> : IValueRawConverter<T>
    {
        public static readonly GenericValueRawConverter<T> Instance = new();

        private GenericValueRawConverter()
        {
        }

        public T? Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            object? o = null;

            if (valueRaw.externref != 0)
            {
                // The externref is an owned value, so we must unroot it afterwards.
                Value.Native.wasmtime_externref_from_raw(storeContext.handle, valueRaw.externref, out var externref);

                try
                {
                    var data = Value.Native.wasmtime_externref_data(storeContext.handle, externref);
                    if (data != IntPtr.Zero)
                    {
                        o = GCHandle.FromIntPtr(data).Target!;
                    }
                }
                finally
                {
                    Value.Native.wasmtime_externref_unroot(externref);
                }
            }

            return (T?)o;
        }

        public void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, T value)
        {
            uint externrefRaw = 0;

            if (value is not null)
            {
                var externref = default(ExternRef);

                var gcHandle = GCHandle.Alloc(value);

                try
                {
                    // The externref allocated here won't be rooted when this method returns
                    // (see comments below), so unlike with the regular `Value`, we don't
                    // need to do a special clean-up in the caller when trying to allocate
                    // multiple (externref) values and one of it fails.
                    if (!Value.Native.wasmtime_externref_new(
                        storeContext.handle,
                        GCHandle.ToIntPtr(gcHandle),
                        Value.Finalizer,
                        ref externref))
                    {
                        throw new WasmtimeException("The host wasn't able to create more GC values at this time.");
                    }
                }
                catch
                {
                    gcHandle.Free();
                    throw;
                }

                try
                {
                    // Convert the externref into a raw value.
                    // Note: The externref data isn't tracked by wasmtime's GC until
                    // it enters WebAssembly, so Store.GC() mustn't be called between
                    // converting the value and passing it to WebAssembly.
                    externrefRaw = Value.Native.wasmtime_externref_to_raw(storeContext.handle, externref);
                }
                finally
                {
                    // We still must unroot the old externref afterwards because
                    // wasmtime_externref_to_raw doesn't transfer ownership.
                    Value.Native.wasmtime_externref_unroot(externref);
                }
            }

            valueRaw.externref = externrefRaw;
        }
    }

#if NET5_0_OR_GREATER
    /// <summary>
    /// Boxes a tuple by reading its items through <see cref="ITuple"/>, which needs no code generated at run time.
    /// </summary>
    internal class ReflectionTupleValueRawConverter<T>
        : IValueRawConverter<T>
    {
        private readonly Type[] types;

        public ReflectionTupleValueRawConverter(Type[] types)
        {
            this.types = types;
        }

        public T Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            throw new NotSupportedException("Cannot unbox tuple");
        }

        public void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, T value)
        {
            var tuple = (ITuple)value!;

            unsafe
            {
                fixed (ValueRaw* ptr = &valueRaw)
                {
                    for (int i = 0; i < types.Length; ++i)
                    {
                        ValueRaw.Box(types[i], storeContext, store, ref *(ptr + i), tuple[i]);
                    }
                }
            }
        }
    }
#endif

    internal class Tuple2ValueRawConverter<T1, T2>
        : IValueRawConverter<ValueTuple<T1, T2>>
    {
        public static readonly Tuple2ValueRawConverter<T1, T2> Instance = new();

        private readonly IValueRawConverter<T1> Converter1;
        private readonly IValueRawConverter<T2> Converter2;

        public Tuple2ValueRawConverter()
        {
            Converter1 = ValueRaw.Converter<T1>();
            Converter2 = ValueRaw.Converter<T2>();
        }

        public (T1, T2) Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            throw new NotSupportedException("Cannot unbox tuple");
        }

        public void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, (T1, T2) value)
        {
            unsafe
            {
                fixed (ValueRaw* ptr = &valueRaw)
                {
                    ref var a = ref *(ptr + 0);
                    ref var b = ref *(ptr + 1);

                    Converter1.Box(storeContext, store, ref a, value.Item1);
                    Converter2.Box(storeContext, store, ref b, value.Item2);
                }
            }
        }
    }

    internal class Tuple3ValueRawConverter<T1, T2, T3>
        : IValueRawConverter<ValueTuple<T1, T2, T3>>
    {
        public static Tuple3ValueRawConverter<T1, T2, T3> Instance = new();

        private readonly IValueRawConverter<T1> Converter1;
        private readonly IValueRawConverter<T2> Converter2;
        private readonly IValueRawConverter<T3> Converter3;

        public Tuple3ValueRawConverter()
        {
            Converter1 = ValueRaw.Converter<T1>();
            Converter2 = ValueRaw.Converter<T2>();
            Converter3 = ValueRaw.Converter<T3>();
        }

        public (T1, T2, T3) Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            throw new NotSupportedException("Cannot unbox tuple");
        }

        public void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, (T1, T2, T3) value)
        {
            unsafe
            {
                fixed (ValueRaw* ptr = &valueRaw)
                {
                    ref var a = ref *(ptr + 0);
                    ref var b = ref *(ptr + 1);
                    ref var c = ref *(ptr + 2);

                    Converter1.Box(storeContext, store, ref a, value.Item1);
                    Converter2.Box(storeContext, store, ref b, value.Item2);
                    Converter3.Box(storeContext, store, ref c, value.Item3);
                }
            }
        }
    }

    internal class Tuple4ValueRawConverter<T1, T2, T3, T4>
        : IValueRawConverter<ValueTuple<T1, T2, T3, T4>>
    {
        public static Tuple4ValueRawConverter<T1, T2, T3, T4> Instance = new();

        private readonly IValueRawConverter<T1> Converter1;
        private readonly IValueRawConverter<T2> Converter2;
        private readonly IValueRawConverter<T3> Converter3;
        private readonly IValueRawConverter<T4> Converter4;

        public Tuple4ValueRawConverter()
        {
            Converter1 = ValueRaw.Converter<T1>();
            Converter2 = ValueRaw.Converter<T2>();
            Converter3 = ValueRaw.Converter<T3>();
            Converter4 = ValueRaw.Converter<T4>();
        }

        public (T1, T2, T3, T4) Unbox(StoreContext storeContext, Store store, in ValueRaw valueRaw)
        {
            throw new NotSupportedException("Cannot unbox tuple");
        }

        public void Box(StoreContext storeContext, Store store, ref ValueRaw valueRaw, (T1, T2, T3, T4) value)
        {
            unsafe
            {
                fixed (ValueRaw* ptr = &valueRaw)
                {
                    ref var a = ref *(ptr + 0);
                    ref var b = ref *(ptr + 1);
                    ref var c = ref *(ptr + 2);
                    ref var d = ref *(ptr + 3);

                    Converter1.Box(storeContext, store, ref a, value.Item1);
                    Converter2.Box(storeContext, store, ref b, value.Item2);
                    Converter3.Box(storeContext, store, ref c, value.Item3);
                    Converter4.Box(storeContext, store, ref d, value.Item4);
                }
            }
        }
    }
}