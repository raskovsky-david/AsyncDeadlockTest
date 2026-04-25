﻿using System;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    // Objetos para los locks
    static readonly object obj1 = new object();
    static readonly object obj2 = new object();

    // Banderas para controlar el timeout del deadlock
    static volatile bool deadlockDetected = false;

    static void Main(string[] args)
    {
        Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║   DEMOSTRACIÓN: DEADLOCK CON ORDEN CÍCLICO DE LOCKS       ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════╝\n");

        Console.WriteLine("📋 ESCENARIO:");
        Console.WriteLine("   Thread 1: lock(obj1) → lock(obj2)");
        Console.WriteLine("   Thread 2: lock(obj2) → lock(obj1)");
        Console.WriteLine("\n🔴 RESULTADO ESPERADO: DEADLOCK\n");
        Console.WriteLine(new string('─', 62));

        // Crear timer para detectar deadlock después de 5 segundos
        var timeoutTimer = new Timer(_ => {
            deadlockDetected = true;
            Console.WriteLine("\n\n⚠️  TIMEOUT: Pasaron 5 segundos - ¡DEADLOCK CONFIRMADO! ⚠️");
        }, null, 5000, Timeout.Infinite);

        // Thread 1
        var thread1 = new Thread(() => {
            Console.WriteLine("\n[THREAD 1] Iniciado...");
            Console.WriteLine("[THREAD 1] Intentando adquirir lock(obj1)...");
            lock (obj1)
            {
                Console.WriteLine("[THREAD 1] ✓ Lock(obj1) adquirido");
                Thread.Sleep(500); // Dar tiempo a Thread 2 para avanzar

                Console.WriteLine("[THREAD 1] Intentando adquirir lock(obj2)...");
                Console.WriteLine("[THREAD 1] ⏳ ESPERANDO... (Thread 2 tiene obj2)");

                if (!deadlockDetected)
                {
                    lock (obj2)
                    {
                        Console.WriteLine("[THREAD 1] ✓ Lock(obj2) adquirido");
                        Console.WriteLine("[THREAD 1] Seción crítica completada");
                    }
                }
            }
        });

        // Thread 2
        var thread2 = new Thread(() => {
            Thread.Sleep(100); // Dejar que Thread 1 adquiera obj1 primero

            Console.WriteLine("\n[THREAD 2] Iniciado...");
            Console.WriteLine("[THREAD 2] Intentando adquirir lock(obj2)...");
            lock (obj2)
            {
                Console.WriteLine("[THREAD 2] ✓ Lock(obj2) adquirido");
                Thread.Sleep(500); // Dar tiempo a Thread 1 para avanzar

                Console.WriteLine("[THREAD 2] Intentando adquirir lock(obj1)...");
                Console.WriteLine("[THREAD 2] ⏳ ESPERANDO... (Thread 1 tiene obj1)");

                if (!deadlockDetected)
                {
                    lock (obj1)
                    {
                        Console.WriteLine("[THREAD 2] ✓ Lock(obj1) adquirido");
                        Console.WriteLine("[THREAD 2] Sección crítica completada");
                    }
                }
            }
        });

        // Iniciar ambos threads
        thread1.Start();
        thread2.Start();

        // Esperar a que terminen o timeout
        bool finished = Task.WaitAll(
            new[] { Task.Run(() => thread1.Join()), Task.Run(() => thread2.Join()) },
            TimeSpan.FromSeconds(6)
        );

        if (!finished)
        {
            Console.WriteLine("\n\n═══════════════════════════════════════════════════════════");
            Console.WriteLine("🔒 ANÁLISIS DEL DEADLOCK:");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine("""
                1️⃣  THREAD 1 adquiere lock(obj1) ✓
                2️⃣  THREAD 2 adquiere lock(obj2) ✓

                3️⃣  THREAD 1 intenta lock(obj2)
                    → BLOQUEADO esperando obj2 (que tiene THREAD 2)

                4️⃣  THREAD 2 intenta lock(obj1)
                    → BLOQUEADO esperando obj1 (que tiene THREAD 1)

                ❌ CÍRCULO VICIOSO:
                   THREAD 1 espera por obj2 ← THREAD 2 espera por obj1 ← THREAD 1

                   Ambos threads están permanentemente bloqueados.
                   Ninguno puede liberar su lock porque está esperando.
                """);

            Console.WriteLine("\n═══════════════════════════════════════════════════════════");
            Console.WriteLine("✅ SOLUCIÓN: Siempre adquirir locks en el MISMO ORDEN");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine("""
                ❌ INCORRECTO (orden inconsistente):
                   Thread A: lock(obj1) → lock(obj2)
                   Thread B: lock(obj2) → lock(obj1)  ← ORDEN DIFERENTE

                ✓ CORRECTO (orden consistente):
                   Thread A: lock(obj1) → lock(obj2)
                   Thread B: lock(obj1) → lock(obj2)  ← MISMO ORDEN
                """);
        }
        else
        {
            Console.WriteLine("\n✓ Threads completados sin deadlock");
        }

        Console.WriteLine("\n[MAIN] Presiona cualquier tecla para salir...");
        Console.ReadKey();
    }
}

/*
 * ¿POR QUÉ HAY DEADLOCK CON .Result?
 *
 * 1. GetDataAsync() retorna una Task<string>
 * 2. .Result espera bloqueando el thread actual
 * 3. Pero await necesita continuar en el mismo contexto (SynchronizationContext)
 * 4. El thread está bloqueado → no puede continuar
 * 5. GetDataAsync nunca puede continuar → DEADLOCK
 *
 * LA REGLA DE ORO: Si un método es async, siempre usa await
 * Nunca mezcles .Result, .Wait() o .GetAwaiter().GetResult() en código async
 */