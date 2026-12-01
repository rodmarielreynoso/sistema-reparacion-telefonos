# sistema-reparacion-telefonos
# 📱 Sistema de Reparación de Teléfonos

## Descripción

Aplicación web para gestionar una tienda de reparación de teléfonos. Permitirá registrar clientes, dispositivos, técnicos y servicios, además de crear y dar seguimiento a las reparaciones, controlar su estado y mantener organizada la información del negocio.

## 🎯 Objetivo

Desarrollar un sistema que facilite la administración de las reparaciones de teléfonos y permita llevar un mejor control de los clientes, dispositivos y servicios realizados.

## 🛠️ Tecnologías

* C# 
* ASP.NET Core
* HTML
* CSS
* JavaScript
* SQL Server
* Git y GitHub
* Visual Studio Code

## 📋 Funciones principales

* Registro de clientes.
* Registro de teléfonos.
* Registro de técnicos.
* Edición y eliminación de cuentas de técnicos por el administrador.
* Gestión de servicios de reparación.
* Creación de órdenes de reparación.
* Seguimiento del estado de las reparaciones.
* Consulta de información de las reparaciones.
* Perfil del cliente con edición de datos de contacto y foto.
* Inventario de repuestos administrado por el administrador y reportes de consumo por reparación.

## Roles del sistema

### Administrador

Es el usuario que tiene el control general del sistema. Su función principal es
supervisar y administrar las actividades del establecimiento. Puede registrar
y gestionar clientes, dispositivos y reparaciones; administrar usuarios y sus
permisos; consultar los pagos realizados; generar facturas y recibos; revisar
los reportes administrativos; supervisar el trabajo de los técnicos y consultar
las estadísticas del negocio.

El administrador y los técnicos son cuentas separadas. El correo inicial del
administrador es `admin@reparaciontelefonos.local`; configura
`AdministradorInicial:Contrasena` mediante secretos o variables de entorno para
que la aplicación cree la cuenta. También puedes cambiar el correo con
`AdministradorInicial:Correo`. No guardes la contraseña en el repositorio.
El rol Administrador no incluye el rol Técnico. Al eliminar un técnico, se
conserva el historial de reparaciones y se quitan las asignaciones activas.
Los técnicos solo pueden consultar su propio historial; el administrador puede
consultar el historial de todos los técnicos.
Los técnicos pueden reportar los repuestos usados únicamente en reparaciones
asignadas a ellos y a sus clientes. Cada reporte descuenta existencias y queda
visible para el administrador en el panel y en Inventario.

## Perfil del cliente e inventario

Los clientes vinculados a una cuenta pueden actualizar su nombre, teléfono,
dirección y foto desde Mi panel. Las fotos aceptadas son PNG, JPG o WebP de
hasta 2 MB.
Si el correo de registro coincide con un cliente existente, se requiere confirmar
la dirección por correo antes de vincular la cuenta y mostrar su historial.

El administrador registra repuestos y entradas de stock desde Inventario. Al
reportar una pieza usada desde los detalles de una reparación, el sistema
registra al técnico, la reparación y la cantidad, descuenta el stock en una
transacción y muestra el reporte en el panel del administrador y en Inventario.
Al crear una reparación, el administrador o técnico también puede indicar los
repuestos y cantidades iniciales; el sistema valida las existencias, descuenta
el stock y registra el consumo junto con la reparación en una sola transacción.
Al iniciar, se precarga un catálogo de piezas comunes con existencia inicial en
cero. El administrador puede editar cada ficha y registrar las entradas reales
de stock para mantener las cantidades alineadas con el inventario físico.
Para aplicar los cambios de base de datos, ejecuta `dotnet ef database update`.

## Métodos de pago

El sistema ofrece efectivo, tarjeta de crédito o débito y transferencia bancaria.
Los pagos en efectivo se entregan en el negocio y los pagos con tarjeta se
procesan en una terminal AZUL; después, el personal confirma el pago en el
sistema. La aplicación no procesa cargos en línea ni solicita o almacena
números de tarjeta o códigos de seguridad. Para transferencias se requiere un
comprobante PDF, PNG o JPG de hasta 5 MB. Los archivos se guardan en
`App_Data/ComprobantesTransferencia`, fuera de `wwwroot`, y solo el administrador
puede consultarlos. Incluye esa carpeta en las copias de seguridad junto con la
base de datos.

## Inicio de sesión externo y recuperación de contraseña

El inicio o registro con Google y Apple (Apple ID/iCloud) solo se habilita cuando
se configuran sus credenciales OAuth fuera del repositorio. Registra como URI de
retorno `https://<dominio>/signin-google` en Google y
`https://<dominio>/signin-apple` en Apple. Configura estas variables en el
entorno del servidor:

* `Authentication__Google__ClientId` y `Authentication__Google__ClientSecret`
* `Authentication__Apple__ClientId` y `Authentication__Apple__ClientSecret`

El secreto de Apple debe ser el JWT de cliente generado con las credenciales de
Sign in with Apple. Las cuentas nuevas creadas con estos proveedores reciben
solo el rol Cliente. Si el correo ya pertenece a una cuenta, no se enlaza
automáticamente; se debe iniciar sesión con el método habitual.

La recuperación de contraseña envía un enlace de un solo uso por SMTP. Configura
`Smtp__Host`, `Smtp__Port`, `Smtp__EnableSsl`, `Smtp__FromAddress`,
`Smtp__Username` y `Smtp__Password` como variables de entorno. El puerto por
defecto es 587 y TLS está habilitado por defecto. Los errores de envío se
registran en el log; el sitio muestra la misma confirmación tanto si el correo
está registrado como si no, para no revelar qué cuentas existen.

## Copias de seguridad

Las copias de seguridad se crean desde la sección protegida de respaldos y se
guardan fuera de `wwwroot`. Descárgalas y almacénalas también en un lugar seguro
separado del servidor. Para recuperar una copia, detén la aplicación, restaura el
archivo `.bak` con SQL Server Management Studio o `RESTORE DATABASE` en SQL
Server y comprueba la base antes de volver a iniciar el sitio. La aplicación no
ofrece restauración web para evitar sobrescribir accidentalmente la base activa.
La cuenta del servicio de SQL Server también debe tener permiso de escritura en
`App_Data/Backups`; si no lo tiene, la creación del respaldo informará del error
sin cambiar la base.
