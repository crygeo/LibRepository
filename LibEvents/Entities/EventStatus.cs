namespace LibEvents.Entities;

public enum EventStatus
{
    Draft       = 0,   // Plantilla, sin participantes ni fecha
    Preparation = 1,   // Activo — suscripciones abiertas (era Open)
    Running     = 2,   // InProgress — cronómetro activo
    Paused      = 3,   // InProgress — cronómetro pausado
    Finished    = 4,   // InProgress terminado — esperando cierre manual
    Closed      = 5,   // Cerrado definitivamente (era Completed)
    Cancelled   = 6,   // Cancelado desde cualquier estado
}
