# KaynMod
# 🌑 Kayn - Character Framework & Perception System

[![RimWorld Version](https://img.shields.io/badge/RimWorld-1.6%20%7C%201.7-brightgreen.svg)]()
[![Mod Architecture](https://img.shields.io/badge/Architecture-Modular%20%2F%20Data--Driven-blue.svg)]()
[![Status](https://img.shields.io/badge/Status-Technical%20Prototype-orange.svg)]()

> **"Un poder absoluto que desafía las leyes naturales, contenido por la prudencia de no ser descubierto."**

Mod para **RimWorld** centrado en el personaje de **Kayn**: una entidad con un poder abrumador desde el inicio de la partida. En lugar de una progresión tradicional de débil a fuerte, la mecánica principal gira en torno a la **contención, el sigilo, la percepción de testigos y la atribución de culpabilidad**.

El mod está diseñado bajo una estricta **arquitectura modular desacoplada**: no depende de librerías externas ni de otros frameworks psiónicos, y cuenta con integración nativa con *Vanilla Psycasts Expanded (VPE)* y los DLCs *Royalty* y *Biotech*.

---

## 📑 Tabla de Contenidos
1. [Premisa y Filosofía de Diseño](#-premisa-y-filosofía-de-diseño)
2. [Motor de Percepción y Testigos](#-motor-de-percepción-y-testigos)
3. [La Esencia de Kayn (Salud y Estados)](#-la-esencia-de-kayn-salud-y-estados)
4. [Catálogo de Habilidades Implementadas](#-catálogo-de-habilidades-implementadas)
5. [Objetos, Armas y Escenario](#-objetos-armas-y-escenario)
6. [Arquitectura del Código](#-arquitectura-del-código)
7. [Guía de Extensión (Cómo añadir contenido)](#-guía-de-extensión)
8. [Hoja de Ruta (Roadmap)](#-hoja-de-ruta)

---

## 🎯 Premisa y Filosofía de Diseño

* **Poder Total desde el Inicio:** Kayn no necesita desbloquear su fuerza; ya está roto. El reto radica en **cuándo y cómo usarlo sin ser descubierto**.
* **Zero Bloat en Salud:** Toda la batería de capacidades, regeneración, maestría, inmunidad y fases de poder se concentran en **un único Hediff** (`Esencia de Kayn`) para mantener limpia la interfaz del colonista.
* **Control Directo:** Pensado para jugarse en control directo con mods como *Perspective Shift* y *Orders! for Perspective Shift*.
* **Open/Closed Principle:** La base del mod está cerrada a modificaciones pero abierta a extensiones. Añadir una habilidad o un estado no requiere editar el código central.
* **Compatibilidad Multi-Versión:** Compila simultáneamente para **RimWorld 1.6** (`.NET Framework 4.8`) y **RimWorld 1.7** (`.NET 10`).

---

## 👁️ Motor de Percepción y Testigos

El núcleo técnico del mod no evalúa la cercanía como un simple radio binario, sino que divide la percepción de cualquier habilidad en una matriz de tres preguntas:

```text
       [ Kayn ejecuta un poder ]
                   │
    ┌──────────────┴──────────────┐
    ▼                             ▼
¿Percibe a Kayn?             ¿Percibe el Efecto?
(LoS, Cono 180°,            (LoS, Visión,
 Invisibilidad, Distancia)    Sonido a través de muros)
    │                             │
    └──────────────┬──────────────┘
                   ▼
       ¿CORRELACIONA A KAYN?
    (¿Sabe el testigo quién fue?)
```

### Factores Evaluados por el Motor:
* **Cono de Visión y Punto Ciego (180°):** Utiliza el vector de rotación de los peones (`pawn.Rotation`). Si un colono está de espaldas a Kayn, este se encuentra en su punto ciego y **no lo ve actuar**, permitiendo el acecho físico sin invisibilidad.
* **Invisibilidad Psicológica:** Comprueba el estado de invisibilidad activa (`InvisibilityUtility`).
* **Línea de Visión (LoS):** Muros, puertas y obstáculos bloquean la visión tanto de Kayn como del impacto.
* **Sentidos y Estado Fisiológico:** Comprueba el nivel de Vista, Oído, Consciencia, si el colono duerme o si está incapacitado.
* **Propagación Acústica:** Los efectos ruidosos se propagan a través de paredes y alertan a peones que estén de espaldas.
* **Filtro de Entidades:** Descarta automáticamente fauna salvaje e insectos para centrar el registro en colonos y humanoides inteligentes.

### 💾 Persistencia y Autolimpieza ("Los muertos no hablan")
A través de `GameComponent_KaynTracker`, los eventos con testigos útiles se almacenan directamente en el archivo `.rws` de la partida:
* Si un evento no tiene testigos que hayan visto algo útil, **se descarta en el acto**.
* Si un testigo muere o es eliminado por Kayn, **se purga de la lista**.
* Si todos los testigos de un evento son eliminados, **el evento se destruye por completo de la memoria**, impidiendo el crecimiento infinito del archivo de guardado.

---

## ⚡ La Esencia de Kayn (Salud y Estados)

Todo el poder pasivo y el rendimiento físico se gestionan desde un único estado: **`Esencia de Kayn` (`Kayn_Awakened`)**, inyectable en cualquier raza derivada de `BasePawn` gracias a `Patches/KaynPatch.xml`.

### 1. Regeneración Automática (`HediffComp_KaynRegeneration`)
* **Curación Celular Pasiva:** Cierra cortes, disparos, contusiones y quemaduras de forma continua cada 20 ticks.
* **Estabilización Sanguínea:** Detiene y revierte la pérdida de sangre automáticamente.

### 2. Batería Psiónica (`HediffComp_KaynPsycastBattery`)
* **Psicofoco Permanente:** Fijado al **100% constante** sin necesidad de meditar.
* **Calor Neuronal Nulo:** Cualquier incremento de calor se disipa instantáneamente a **0**.
* **Enlace Psíquico:** Otorga nivel 6 automático con *Royalty* instalado.
* **Compatibilidad VPE:** Si *Vanilla Psycasts Expanded* está instalado, mantiene al menos **100 puntos psiónicos**.

### 3. Maestría Absoluta (`HediffComp_KaynMastery`)
* Fija todas las habilidades del portador a nivel **20** y evita la degradación de experiencia.

### 4. Inmunidad Biológica Universal (`HediffComp_KaynImmunity`)
* Purga periódicamente enfermedades inmunizables, infecciones, parásitos, dolencias crónicas, intoxicación alimentaria y acumulación tóxica (sin tocar prótesis, implantes, heridas físicas ni hediffs de Kayn).

### 5. Integración Psíquica y Biotech (`KaynBiotechIntegration`)
* Anula de forma nativa (sin Harmony) los pensamientos `PsychicDrone` y `PsychicSuppression`.
* Con *Biotech* instalado, añade en todas las fases: `+1000` ancho de banda mecanizador, `+8` grupos de control, `+500%` velocidad de reparación y `+500%` velocidad de gestación.

### 6. Niveles de Liberación Física (Data-Driven)
Un botón conmutador (*Gizmo*) en la barra permite alterar el grado de contención física en tiempo real:

| Estado | Capacidades (Salud) | Estadísticas Destacadas | Combate y Supervivencia |
| :--- | :--- | :--- | :--- |
| **Contenido** (`0.1`) | `+0%` | `+1000` recup. entropía, `+500` entropía máx., `+2.0` sensibilidad psíquica, `-0.2` umbral de colapso | Kayn se camufla como un humano corriente. |
| **Despertado** (`1.0`) | `+500%` Movimiento, Manipulación, Vista, Consciencia y Oído | `+500%` Vel. Trabajo e Investigación, `+600%` Minería, `+500 kg` carga, `+30` esquiva, `+15` puntería | Sin dolor, inmune a choque/supresión psíquica, `x3` daño CaC, `-40%` daño recibido, `0.5x` cooldown CaC/distancia, `0.4x` apuntado, confort `-50°C` a `+50°C`. |
| **Liberado** (`2.0`) | `+1000%` Movimiento, Manipulación, Vista, Consciencia y Oído | `+1000%` Vel. Trabajo, Investigación y Minería, `+1000 kg` carga, `+90` esquiva, `+80` puntería | Sin dolor, sin colapsos (`-1.0`), `0.1x` hambre/descanso, `x10` daño CaC, `-80%` daño recibido, `0.2x` cooldown CaC/distancia, `0.1x` apuntado, sin stagger ni inflamabilidad, inmune a toxinas, confort `-150°C` a `+150°C`. |

*(Controlable mediante **clic izquierdo** para rotar de fase o **clic derecho** para desplegar menú de selección directa).*

---

## 🔮 Catálogo de Habilidades Implementadas

Todas las habilidades proyectan su radio máximo alrededor de Kayn al pasar el ratón por encima (`GizmoUpdateOnMouseover`):

| Habilidad | DefName | Tipo | Alcance | Ruido | Descripción |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Paso Sombrío** | `Kayn_Teleport` | Suelo | 600 | 6 | Teletransporte instantáneo atravesando muros en 0 fotogramas (sin interpolación visual). |
| **Velo de Sombras** | `Kayn_Toggle_Invisibility` | Pawn | 20 | 0 | Conmutador (Toggle) de invisibilidad permanente. Se disipa al morir. |
| **Restaurar Miembros** | `Kayn_Regenerate_Limbs` | Pawn | 15 | 8 | Reconstruye instantáneamente extremidades u órganos perdidos en Kayn o aliados. |
| **Restauración Sombría** | `Kayn_Heal_Wounds` | Pawn | 200 | 0 | Cierra heridas físicas sin alterar prótesis biónicas, implantes ni otros hediffs. |
| **Alzar de las Sombras** | `Kayn_Resurrect` | Pawn | 15 | 15 | Resucita a un cadáver recomponiendo órganos vitales o cabeza y evitando la psicosis. |
| **Guadaña de Sombras** | `Kayn_Summon_Scythe` | Pawn | 1 | 6 | Invoca o disipa instantáneamente la `Guadaña de Sombras` de Kayn. |
| **Letargo Umbrío** | `Kayn_Slumber_Ability` | Pawn | 22 | 0 | Induce un sueño profundo inmediato (`Kayn_Slumber`) de forma silenciosa e imperceptible. |
| **Fisura Abisal** | `Kayn_Test_Cataclysm` | Área | 35 | 50 | Detonación masiva de radio `4.9`. Dibuja el círculo de impacto en vivo bajo el cursor. |
| **Chispa Remota** | `Kayn_Test_Flame` | Suelo | 15 | 5 | Inicia fuego a distancia. Acción discreta de Kayn con efecto visible. |
| **Presión Mental** | `Kayn_Test_TargetPawn` | Pawn | 25 | 0 | Aturde a un objetivo. Kayn visible sin manifestación gráfica del proyectil. |
| **Transferir Esencia** | `Kayn_Awaken_Other` | Pawn | 3 | 10 | Despierta a otro ser otorgándole la `Esencia de Kayn`. |
| **Pulso Fantasma** | `Kayn_Test_Invisible` | Área | 20 | 0 | Disparo de prueba 100% imperceptible (sin ruido, sin luz, sin gestos). |

---

## 🗡️ Objetos, Armas y Escenario

* **Núcleo de las Sombras (`Kayn_EssenceCore`):** Artefacto consumible de un solo uso que otorga la `Esencia de Kayn` mediante `CompUseEffect_AwakenKayn` (no usable por mecanoides ni portadores ya despertados).
* **Guadaña de Sombras (`Kayn_ShadowScythe`):** Arma cuerpo a cuerpo única indestructible que se destruye al soltarla (`destroyOnDrop`). Cuenta con ataques de corte (`45` daño, `110%` penetración) y estocada (`40` daño, `140%` penetración).
* **Escenario `El Despertar de Kayn` (`Kayn_Awakening_Scenario`):** Inicio en solitario con cápsula de escape, un `Núcleo de las Sombras`, `500` de plata y `20` raciones de supervivencia.

---

## 🏗️ Arquitectura del Código

El proyecto está organizado en módulos desacoplados bajo el espacio de nombres `KaynMod`:

```text
KaynMod/
├── 1.6/
│   └── Assemblies/
│       └── KaynMod.dll                  # Compilado para RimWorld 1.6 (net48)
├── 1.7/
│   └── Assemblies/
│       └── KaynMod.dll                  # Compilado para RimWorld 1.7 (net10.0)
├── About/
│   └── about.xml                        # Metadatos del mod para RimWorld
├── Defs/
│   ├── AbilityDefs/
│   │   └── Kayn_TestAbilities.xml       # Definiciones de las 12 habilidades
│   ├── HediffDefs/
│   │   └── Kayn_Hediffs.xml             # Esencia de Kayn, Velo de Sombras y Letargo Umbrío
│   ├── ScenarioDefs/
│   │   └── Kayn_Scenario.xml            # Escenario inicial "El Despertar de Kayn"
│   ├── StateDefs/
│   │   └── Kayn_States.xml              # Definición XML de los estados de liberación
│   └── ThingDefs/
│       ├── Kayn_Items.xml               # Núcleo de las Sombras
│       └── Kayn_Weapons.xml             # Guadaña de Sombras
├── Patches/
│   └── KaynPatch.xml                    # Inyección de CompKayn en BasePawn
├── Textures/
│   └── UI/Abilities/                    # Iconos personalizados (.dds y .png)
├── LoadFolders.xml                      # Enrutamiento de carpetas 1.6 / 1.7
└── Project/
    ├── KaynMod.csproj                   # Proyecto SDK multi-target (net48;net10.0)
    └── Source/
        ├── Abilities/
        │   ├── CompKayn.cs              # Puente ligero ThingComp
        │   ├── Command_KaynAbility.cs   # Gizmo de habilidad con dibujado de alcance
        │   ├── HediffComp_KaynImmunity.cs       # Inmunidad biológica universal
        │   ├── HediffComp_KaynMastery.cs        # Habilidades fijadas a 20
        │   ├── HediffComp_KaynPsycastBattery.cs # Psicofoco 100%, calor 0, psylink 6 y VPE
        │   ├── HediffComp_KaynRegeneration.cs   # Regeneración pasiva de heridas/sangre
        │   ├── KaynAbilityDef.cs        # Def personalizado con datos sensoriales y Worker
        │   ├── KaynAbilityWorker.cs     # Clase base modular de habilidades
        │   ├── KaynBiotechIntegration.cs # Inmunidad psíquica nativa y stats Biotech
        │   ├── KaynTargeting.cs         # Gestión de ratón, targeting e invocación del motor
        │   └── Workers/                 # Lógica individualizada por habilidad
        │       ├── Worker_Awaken.cs
        │       ├── Worker_Cataclysm.cs
        │       ├── Worker_Flame.cs
        │       ├── Worker_HealWounds.cs
        │       ├── Worker_RegenerateLimbs.cs
        │       ├── Worker_Resurrect.cs
        │       ├── Worker_ShadowScythe.cs
        │       ├── Worker_Slumber.cs
        │       ├── Worker_Stun.cs
        │       ├── Worker_Teleport.cs
        │       └── Worker_ToggleInvisibility.cs
        ├── Debug/
        │   └── KaynDebugger.cs          # Formateador del reporte de testigos en consola
        ├── Items/
        │   └── CompUseEffect_AwakenKayn.cs # Efecto de consumo del Núcleo de las Sombras
        ├── Perception/
        │   ├── GameComponent_KaynTracker.cs # Memoria persistente serializable
        │   ├── KaynAbilityEvent.cs      # Modelo de datos del evento registrado
        │   └── PerceptionEvaluator.cs   # Algoritmo de conos, distancias y correlación
        └── States/
            ├── Gizmo_KaynStateSelector.cs # Selector dinámico que auto-descubre estados
            └── KaynStateDef.cs          # Estructura de datos de un estado
```

---

## 🛠️ Guía de Extensión

### ¿Cómo añadir una nueva Habilidad?
1. Crea una clase que herede de `KaynAbilityWorker` en `Project/Source/Abilities/Workers/`:
   ```csharp
   namespace KaynMod
   {
       public class Worker_MiHabilidad : KaynAbilityWorker
       {
           public override void Apply(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
           {
               // Tu lógica aquí
           }
       }
   }
   ```
2. Añade la definición en `Defs/AbilityDefs/`:
   ```xml
   <KaynMod.KaynAbilityDef>
     <defName>Kayn_MiHabilidad</defName>
     <label>Mi Habilidad</label>
     <workerClass>KaynMod.Worker_MiHabilidad</workerClass>
     <range>25</range>
     <isKaynActionVisible>true</isKaynActionVisible>
     <hasVisualEffect>true</hasVisualEffect>
     <acousticRadius>12</acousticRadius>
   </KaynMod.KaynAbilityDef>
   ```
3. Compila con `dotnet build` desde `Project/`. **El mod la integrará automáticamente para 1.6 y 1.7.**

### ¿Cómo añadir un nuevo Estado de Liberación?
1. Añade una fase (`<li>`) en `Defs/HediffDefs/Kayn_Hediffs.xml` con su modificador (`minSeverity`).
2. Añade un bloque en `Defs/StateDefs/Kayn_States.xml`:
   ```xml
   <KaynMod.KaynStateDef>
     <defName>KaynState_Overload</defName>
     <label>Sobrecarga (+2000%)</label>
     <order>3</order>
     <hediffSeverity>3.0</hediffSeverity>
     <iconPath>UI/Abilities/PotencialFisico</iconPath>
     <iconColor>(0.8, 0.2, 1.0)</iconColor>
     <moteText>¡SOBRECARGA!</moteText>
     <moteColor>(0.8, 0.2, 1.0)</moteColor>
   </KaynMod.KaynStateDef>
   ```
*(No requiere recompilar C#; el juego lo carga y añade al menú de inmediato).*

---

## 🗺️ Hoja de Ruta

- [x] **Fase 1: Laboratorio Técnico y Motor de Percepción** (Completada)
  - [x] Sistema propio desacoplado de habilidades.
  - [x] Conos de visión, línea de visión y acústica.
  - [x] Correlación de culpa e invisibilidad psicológica.
  - [x] Memoria persistente serializable con autolimpieza.
  - [x] Arquitectura modular basada en Workers y States.
  - [x] Soporte multi-versión para RimWorld 1.6 y 1.7.
- [ ] **Fase 2: Consecuencias y Red de Rumores**
  - [ ] Testigos que escapan del mapa llevan información a su facción de origen.
  - [ ] Sistema de sospecha gradual antes de la hostilidad abierta.
  - [ ] Reacciones de los colonos según sus rasgos (miedo, adoración, desconfianza).
- [ ] **Fase 3: Manifestación Visual e Identidad de Kayn**
  - [x] Escenario de inicio narrativo preconfigurado (`Kayn_Awakening_Scenario`).
  - [ ] Completar texturas personalizadas para los iconos restantes, el núcleo y la guadaña.
  - [ ] Efectos de partículas (*Flecks*) y sonidos propios para cada poder.

---

## 📄 Licencia y Créditos
* **Autor:** KPL
* **Compatibilidad:** RimWorld 1.6 y 1.7
* Código diseñado como software libre bajo fines de aprendizaje y modding de RimWorld.
