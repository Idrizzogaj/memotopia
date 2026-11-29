import { Module } from '@nestjs/common';
import { PassportModule } from '@nestjs/passport';
import { AuthModule } from '~modules/auth/auth.module';
import { PushService } from './push.service';
import { PushProvider } from './push-provider';
import { PushController } from './push.controller';
@Module({ imports: [AuthModule, PassportModule.register({ defaultStrategy: 'jwt' })],
    providers: [PushProvider, PushService], controllers: [PushController], exports: [PushService] })
export class PushModule {}
