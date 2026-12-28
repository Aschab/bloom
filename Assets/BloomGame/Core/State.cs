using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Writes a running battle to bytes and brings it back, whatever classes it is made of. Tuning data is not copied: both sides point to the same loaded files.
    /// Only for bug reports. A report opens in the version that wrote it, which Layout checks. Player saves use RunSave.
    /// </summary>
    public sealed class State
    {
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        static readonly Dictionary<Type, FieldInfo[]> fields = new(); static readonly Assembly core = typeof(State).Assembly;
        sealed class Same : IEqualityComparer<object> { bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b); int IEqualityComparer<object>.GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o); }

        readonly List<object> data = new(); readonly Dictionary<object, int> known = new(new Same()); readonly Dictionary<object, int> seen = new(new Same()); readonly List<object> made = new();
        BinaryWriter w; BinaryReader r;

        public State(params object[] tuning) { foreach (var t in tuning) Know(t); }

        void Know(object o)
        {
            if (o == null || o is string || o.GetType().IsPrimitive || o.GetType().IsEnum) return; var t = o.GetType(); if (!t.IsValueType) { if (known.ContainsKey(o)) return; known[o] = data.Count; data.Add(o); }
            if (o is IDictionary d) foreach (var v in d.Values) Know(v); else if (o is IEnumerable e) foreach (var v in e) Know(v); else foreach (var f in Fields(t)) Know(f.GetValue(o));
        }

        static FieldInfo[] Fields(Type t)
        {
            if (fields.TryGetValue(t, out var f)) return f; var all = new List<FieldInfo>(); for (var x = t; x != null && x != typeof(object); x = x.BaseType) all.AddRange(x.GetFields(Own)); return fields[t] = all.ToArray();
        }

        /// <summary>Changes whenever a rule class gains, loses or renames a field.</summary>
        public static uint Layout
        {
            get { uint h = 2166136261; var types = core.GetTypes(); Array.Sort(types, (a, b) => string.CompareOrdinal(a.FullName, b.FullName)); foreach (var t in types) { if (t.FullName.Contains('<') || t.IsEnum) continue; Mix(t.FullName); foreach (var f in Fields(t)) { Mix(f.Name); Mix(f.FieldType.Name); } } return h; void Mix(string s) { foreach (char c in s) h = (h ^ c) * 16777619; } }
        }

        public void Write(BinaryWriter to, params object[] roots) { w = to; seen.Clear(); foreach (var o in roots) Put(typeof(object), o); }
        public object[] Read(BinaryReader from, int count) { r = from; made.Clear(); var o = new object[count]; for (int k = 0; k < count; k++) o[k] = Get(typeof(object)); return o; }

        static bool Plain(Type t) => t == typeof(int) || t == typeof(float) || t == typeof(byte) || t == typeof(Agent) || t == typeof(Vector3) || t == typeof(Vector4);
        static Span<byte> Raw(Array a) => a switch { int[] x => MemoryMarshal.AsBytes(x.AsSpan()), float[] x => MemoryMarshal.AsBytes(x.AsSpan()), byte[] x => x, Agent[] x => MemoryMarshal.AsBytes(x.AsSpan()), Vector3[] x => MemoryMarshal.AsBytes(x.AsSpan()), Vector4[] x => MemoryMarshal.AsBytes(x.AsSpan()), _ => throw new ArgumentException(a.GetType().Name) };

        // 0 nothing, 1 tuning data, 2 written before, 3 new and of the declared type, 4 new with its type named
        void Put(Type t, object v)
        {
            if (t == typeof(string)) { w.Write(v != null); if (v != null) w.Write((string)v); return; } if (t.IsEnum) { w.Write(Convert.ToInt32(v)); return; }
            if (t.IsPrimitive) { switch (v) { case int x: w.Write(x); break; case uint x: w.Write(x); break; case float x: w.Write(x); break; case bool x: w.Write(x); break; case byte x: w.Write(x); break; default: throw new NotSupportedException(t.Name); } return; }
            if (t.IsValueType) { foreach (var f in Fields(t)) Put(f.FieldType, f.GetValue(v)); return; }
            if (v == null) { w.Write((byte)0); return; } if (known.TryGetValue(v, out int i)) { w.Write((byte)1); w.Write(i); return; } if (seen.TryGetValue(v, out i)) { w.Write((byte)2); w.Write(i); return; }
            seen[v] = seen.Count; var real = v.GetType(); w.Write((byte)(real == t ? 3 : 4)); if (real != t) w.Write(real.FullName);
            if (v is Array a) { w.Write(a.Length); var e = real.GetElementType(); if (Plain(e)) w.Write(Raw(a)); else foreach (var x in a) Put(e, x); }
            else if (v is IEnumerable list && real.IsGenericType) { var e = real.GetGenericArguments()[0]; w.Write(((ICollection)v).Count); foreach (var x in list) Put(e, x); }
            else foreach (var f in Fields(real)) Put(f.FieldType, f.GetValue(v));
        }

        object Get(Type t)
        {
            if (t == typeof(string)) return r.ReadBoolean() ? r.ReadString() : null; if (t.IsEnum) return Enum.ToObject(t, r.ReadInt32());
            if (t.IsPrimitive) return t == typeof(int) ? r.ReadInt32() : t == typeof(uint) ? r.ReadUInt32() : t == typeof(float) ? r.ReadSingle() : t == typeof(bool) ? r.ReadBoolean() : t == typeof(byte) ? r.ReadByte() : throw new NotSupportedException(t.Name);
            if (t.IsValueType) { var s = Activator.CreateInstance(t); foreach (var f in Fields(t)) f.SetValue(s, Get(f.FieldType)); return s; }
            int how = r.ReadByte(); if (how == 0) return null; if (how == 1) return data[r.ReadInt32()]; if (how == 2) return made[r.ReadInt32()]; if (how == 4) t = core.GetType(r.ReadString(), true);
            if (t.IsArray) { var e = t.GetElementType(); var a = Array.CreateInstance(e, r.ReadInt32()); made.Add(a); if (Plain(e)) { var raw = Raw(a); r.ReadBytes(raw.Length).AsSpan().CopyTo(raw); } else for (int k = 0; k < a.Length; k++) a.SetValue(Get(e), k); return a; }
            if (t.IsGenericType) { var list = Activator.CreateInstance(t); made.Add(list); var e = t.GetGenericArguments()[0]; int n = r.ReadInt32(); var add = t.GetMethod(t.GetGenericTypeDefinition() == typeof(Queue<>) ? "Enqueue" : "Add"); for (int k = 0; k < n; k++) add.Invoke(list, new[] { Get(e) }); return list; }
            var o = FormatterServices.GetUninitializedObject(t); made.Add(o); foreach (var f in Fields(t)) f.SetValue(o, Get(f.FieldType)); return o;
        }
    }
}
