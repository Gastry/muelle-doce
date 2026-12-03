# Acuerdos de trabajo

Lee SPEC.md antes de modificar el proyecto. El coordinador asigna una carpeta por encargo. Interfaz trabaja en web/, API y dominio en server/, y aceptación en qa/. El revisor formula las expectativas desde el contrato HTTP, sin importar la implementación. Si una regla resulta ambigua, registra la duda y solicita una decisión. Conserva los casos que detectan regresiones.

El coordinador revisa el diff completo, prepara el índice de Git de una entrega y ejecuta `python tools/scope.py ROL` antes de aceptarla. El arnés verifica los archivos preparados para ese commit. La persona responsable puede revisar cambios de contrato y aprobar despliegues con credenciales en el entorno de GitHub. Las credenciales y los datos de empresas quedan fuera del repositorio.
